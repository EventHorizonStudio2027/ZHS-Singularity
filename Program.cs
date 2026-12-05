using System;
using System.Diagnostics;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace ZHSSingularity;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var arg = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "/s";
        if (arg.StartsWith("/c") || arg.StartsWith("-c"))
        {
            // A screensaver's /c entry point must not start fullscreen playback.
            System.Windows.Forms.MessageBox.Show(
                "ZHS Singularity - Zero Horizon Studios\n\n" +
                "A real-time 3D screensaver. No settings are required.\n" +
                "Move your mouse or press any key to exit.",
                "ZHS Singularity",
                System.Windows.Forms.MessageBoxButtons.OK,
                System.Windows.Forms.MessageBoxIcon.Information);
            return 0;
        }

        if (arg.StartsWith("/p") || arg.StartsWith("-p"))
        {
            // Windows requests a tiny Control Panel preview window.
            // Not yet implemented, rather than hijacking the desktop with fullscreen.
            return 0;
        }

        bool windowed = arg == "--windowed";
        try
        {
            var game = new GameWindowSettings
            {
                UpdateFrequency = 60,
            };
            var native = new NativeWindowSettings
            {
                APIVersion = new Version(3, 3),
                Profile = ContextProfile.Core,
                Flags = ContextFlags.ForwardCompatible,
                Title = "ZHS Singularity",
                ClientSize = windowed ? new Vector2i(1280, 720) : new Vector2i(1920, 1080),
                WindowBorder = windowed ? WindowBorder.Resizable : WindowBorder.Hidden,
                WindowState = windowed ? WindowState.Normal : WindowState.Fullscreen,
                StartVisible = true,
            };
            using var screen = new SingularityWindow(game, native, windowed);
            screen.Run();
            return 0;
        }
        catch (Exception ex)
        {
            var message = "Could not start ZHS Singularity. A graphics driver supporting OpenGL 3.3 is required.\n\n" + ex;
            try { System.Windows.Forms.MessageBox.Show(message, "ZHS Singularity error"); }
            catch { Console.Error.WriteLine(message); }
            return 1;
        }
    }
}

internal sealed class SingularityWindow : GameWindow
{
    private readonly Stopwatch clock = new();
    private readonly bool windowed;
    private int shaderProgram;
    private int vertexArray;
    private int timeUniform;
    private int resolutionUniform;

    public SingularityWindow(GameWindowSettings game, NativeWindowSettings native, bool windowed)
        : base(game, native) => this.windowed = windowed;

    protected override void OnLoad()
    {
        base.OnLoad();
        VSync = VSyncMode.On;
        if (!windowed) CursorState = OpenTK.Windowing.Common.CursorState.Hidden;
        int vs = Compile(ShaderType.VertexShader, VertexShader);
        int fs = Compile(ShaderType.FragmentShader, FragmentShader);
        shaderProgram = GL.CreateProgram();
        GL.AttachShader(shaderProgram, vs);
        GL.AttachShader(shaderProgram, fs);
        GL.LinkProgram(shaderProgram);
        GL.GetProgram(shaderProgram, GetProgramParameterName.LinkStatus, out int linked);
        if (linked == 0) throw new InvalidOperationException(GL.GetProgramInfoLog(shaderProgram));
        GL.DetachShader(shaderProgram, vs);
        GL.DetachShader(shaderProgram, fs);
        GL.DeleteShader(vs);
        GL.DeleteShader(fs);
        vertexArray = GL.GenVertexArray();
        timeUniform = GL.GetUniformLocation(shaderProgram, "uTime");
        resolutionUniform = GL.GetUniformLocation(shaderProgram, "uResolution");
        GL.Disable(EnableCap.DepthTest);
        GL.Viewport(0, 0, Size.X, Size.Y);
        clock.Start();
    }

    private static int Compile(ShaderType type, string source)
    {
        var id = GL.CreateShader(type);
        GL.ShaderSource(id, source);
        GL.CompileShader(id);
        GL.GetShader(id, ShaderParameter.CompileStatus, out int ok);
        if (ok == 0) throw new InvalidOperationException(GL.GetShaderInfoLog(id));
        return id;
    }

    protected override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);
        GL.Clear(ClearBufferMask.ColorBufferBit);
        GL.UseProgram(shaderProgram);
        GL.Uniform1(timeUniform, (float)clock.Elapsed.TotalSeconds);
        GL.Uniform2(resolutionUniform, (float)Size.X, (float)Size.Y);
        GL.BindVertexArray(vertexArray);
        GL.DrawArrays(PrimitiveType.Triangles, 0, 3);
        SwapBuffers();
    }

    protected override void OnResize(ResizeEventArgs e)
    {
        base.OnResize(e);
        GL.Viewport(0, 0, Math.Max(1, Size.X), Math.Max(1, Size.Y));
    }

    protected override void OnKeyDown(KeyboardKeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!windowed || e.Key == OpenTK.Windowing.GraphicsLibraryFramework.Keys.Escape) Close();
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (!windowed) Close();
    }

    protected override void OnMouseMove(MouseMoveEventArgs e)
    {
        base.OnMouseMove(e);
        // Avoid instantly exiting because of an initial synthetic cursor event.
        if (!windowed && clock.Elapsed.TotalSeconds > 1.25 && e.Delta.LengthSquared > 9f) Close();
    }

    protected override void OnUnload()
    {
        if (vertexArray != 0) GL.DeleteVertexArray(vertexArray);
        if (shaderProgram != 0) GL.DeleteProgram(shaderProgram);
        base.OnUnload();
    }

    private const string VertexShader = """
#version 330 core
void main() {
    vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2);
    gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0);
}
""";

    private const string FragmentShader = """
#version 330 core
out vec4 FragColor;
uniform vec2 uResolution;
uniform float uTime;
#define PI 3.141592653589793

float hash11(float n){ return fract(sin(n*127.1)*43758.5453123); }
float hash21(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453123); }
float noise(vec2 x) {
    vec2 i=floor(x), f=fract(x); f=f*f*(3.-2.*f);
    return mix(mix(hash21(i),hash21(i+vec2(1,0)),f.x),
               mix(hash21(i+vec2(0,1)),hash21(i+vec2(1,1)),f.x),f.y);
}
float fbm(vec2 x) {
    float s=0., a=.5;
    for(int i=0;i<4;i++){s+=a*noise(x); x=x*2.03+13.7; a*=.5;}
    return s;
}
vec3 rotY(vec3 p,float a) {
    float s=sin(a),c=cos(a);
    return vec3(c*p.x+s*p.z,p.y,-s*p.x+c*p.z);
}
vec3 objectLocal(vec3 p) {
    p-=vec3(-.79,.12+.115*sin(uTime*.85),0.);
    return rotY(p,-uTime*.265+.07);
}
// A diamond-section prism: two front faces meet at a genuine sharp vertical ridge.
float obeliskSdf(vec3 p){
    vec3 q=objectLocal(p);
    float taper=1.-.30*smoothstep(1.12,1.52,abs(q.y));
    float cross=(abs(q.x)+abs(q.z))*.78-.52*taper;
    float cap=abs(q.y)-1.53;
    return max(cross,cap);
}
float sdSegment(vec2 p,vec2 a,vec2 b){
    vec2 pa=p-a,ba=b-a;
    return length(pa-ba*clamp(dot(pa,ba)/dot(ba,ba),0.,1.));
}
float glyphDist(vec2 p,int glyph) {
    float d=10.;
    if(glyph==0) {
        // Z: true vector strokes; no malformed font texture.
        d=min(d,sdSegment(p,vec2(-.45,.58),vec2(.45,.58)));
        d=min(d,sdSegment(p,vec2(.45,.58),vec2(-.45,-.58)));
        d=min(d,sdSegment(p,vec2(-.45,-.58),vec2(.45,-.58)));
    } else if(glyph==1) {
        d=min(d,sdSegment(p,vec2(-.43,-.58),vec2(-.43,.58)));
        d=min(d,sdSegment(p,vec2(.43,-.58),vec2(.43,.58)));
        d=min(d,sdSegment(p,vec2(-.43,0.),vec2(.43,0.)));
    } else {
        d=min(d,sdSegment(p,vec2(.43,.58),vec2(-.43,.58)));
        d=min(d,sdSegment(p,vec2(-.43,.58),vec2(-.43,0.)));
        d=min(d,sdSegment(p,vec2(-.43,0.),vec2(.43,0.)));
        d=min(d,sdSegment(p,vec2(.43,0.),vec2(.43,-.58)));
        d=min(d,sdSegment(p,vec2(.43,-.58),vec2(-.43,-.58)));
    }
    return d;
}
vec3 objectSurface(vec3 p,vec3 normal,vec3 ray) {
    vec3 q=objectLocal(p);
    float a=atan(q.x,q.z);
    // Text straddles the angular ridge, folding naturally onto both front faces.
    vec2 letter=vec2(a/.85,0.);
    int ch = q.y>.42 ? 0 : (q.y>-.42 ? 1:2);
    letter.y=(q.y-(ch==0?.85:(ch==1?0.:-.85)))/.32;
    float g=glyphDist(letter,ch);
    float mask=(1.-smoothstep(.052,.105,g))*step(abs(a),.85)*step(abs(letter.y),.80);
    float violet=1.-smoothstep(-.50,.6,a);
    vec3 face=mix(vec3(.007,.052,.075),vec3(.061,.014,.105),violet);
    float crack=pow(1.-abs(sin(q.y*15.+sin(a*18.)*1.7+fbm(q.yz*3.)*8.)),30.);
    float beat=.76+.24*sin(uTime*1.6);
    float fres=pow(1.-abs(dot(normal,-ray)),3.);
    float edge=pow(1.-abs(sin(a*2.+PI*.5)),24.);
    float dither=fbm(q.xy*12.)*.08;
    vec3 ink=mix(vec3(.11,.8,1.5),vec3(.79,.16,1.22),violet);
    float faceLight=.14+.42*max(0.,dot(normal,normalize(vec3(.7,.9,1.2))));
    vec3 col=face*(.48+faceLight+dither);
    col+=ink*mask*(.70+.30*beat)*2.65;
    col+=ink*crack*(.09+.08*beat);
    col+=mix(vec3(.1,.75,1.3),vec3(.65,.24,1.2),violet)*(.20*fres+.1*edge);
    col+=vec3(.35,.66,.99)*pow(max(dot(reflect(-normalize(vec3(.55,.7,1.)),normal),-ray),0.),35.)*.25;
    return col;
}
vec3 calcNormal(vec3 p) {
    float h=.0018;
    return normalize(vec3(
        obeliskSdf(p+vec3(h,0,0))-obeliskSdf(p-vec3(h,0,0)),
        obeliskSdf(p+vec3(0,h,0))-obeliskSdf(p-vec3(0,h,0)),
        obeliskSdf(p+vec3(0,0,h))-obeliskSdf(p-vec3(0,0,h))));
}
float march(vec3 ro,vec3 rd, out vec3 hit, int count) {
    float t=.02;
    for(int i=0;i<100;i++){
        if(i>=count || t>12.)break;
        hit=ro+rd*t;
        float d=obeliskSdf(hit);
        if(d<.0036) return t;
        t+=max(d*.69,.011);
    }
    return -1.;
}
vec3 cosmicBackdrop(vec2 uv){
    // Compact gravitational-lensing approximation around a black-hole silhouette.
    vec2 center=vec2(.39,.105);
    vec2 v=uv-center;
    float r=length(v), ang=atan(v.y,v.x);
    vec2 lensUv=uv + v*(.0035/(r*r+.009));
    vec3 sky=vec3(.0018,.003,.014);
    float neb=fbm(lensUv*3.4+vec2(uTime*.009,.4));
    float dust=pow(max(0.,neb-.47),2.)*1.35;
    sky+=vec3(.07,.013,.19)*dust;
    sky+=vec3(.006,.056,.13)*pow(max(0.,fbm(lensUv*4.3+5.)-.49),2.)*3.;
    // Subpixel stars with slow twinkle.
    vec2 st=lensUv*vec2(170.,140.);
    vec2 id=floor(st), f=fract(st)-.5;
    float rare=step(.989,hash21(id));
    float sz=mix(.11,.31,hash21(id+9.));
    float star=rare*(1.-smoothstep(.015,sz,length(f)))*( .5+.5*sin(uTime*.5+hash21(id+7.)*6.));
    sky+=vec3(.32,.65,1.)*star*1.5;
    // Inclined, turbulent, hot rotating accretion disk.
    vec2 disk=vec2(v.x,v.y/.28);
    float rho=length(disk), phi=atan(disk.y,disk.x);
    float swirl=sin(phi*7.-uTime*1.35+rho*43.+fbm(disk*11.)*6.);
    float wisps=fbm(vec2(phi*3.+uTime*.18,rho*21.-uTime*.9));
    float ring=smoothstep(.125,.20,rho)*(1.-smoothstep(.39,.59,rho));
    float optical=clamp(.40+.34*swirl+.75*wisps,0.,1.5);
    float beaming=clamp(.65+.75*cos(phi-.65),.28,1.55);
    vec3 warm=mix(vec3(.09,.32,1.15),vec3(1.55,.62,.22),clamp((rho-.15)*3.1,0.,1.));
    vec3 plasma=warm*ring*optical*beaming*1.25;
    // An apparent upper/lower bent arc created by lensing the disk.
    float warp=exp(-pow((r-.143)/.014,2.));
    float bent=warp*(.18+.82*pow(abs(sin(ang)),1.5));
    plasma+=vec3(.40,.77,1.2)*bent*.72;
    // Dark event horizon and high-intensity photon ring.
    float shadow=1.-smoothstep(.105,.124,r);
    sky=sky*(1.-shadow);
    plasma*=1.-shadow;
    float photon=exp(-pow((r-.126)/.006,2.));
    plasma+=vec3(.70,.80,1.1)*photon*.88;
    float bloom=exp(-pow((r-.17)/.13,2.));
    plasma+=vec3(.045,.085,.20)*bloom;
    return sky+plasma;
}
vec3 floorSurface(vec3 p,vec3 ro,vec3 rd) {
    vec2 grid=p.xz*1.5;
    vec2 line=abs(fract(grid)-.5);
    float bar=1.-smoothstep(.475,.495,max(line.x,line.y));
    float halo=pow(max(0.,1.-abs(p.x+.8)*.22),2.);
    vec3 col=vec3(.004,.011,.025)+bar*vec3(.016,.075,.10)*halo;
    vec3 refRay=reflect(rd,vec3(0.,1.,0.));
    vec3 hit=vec3(0.);
    float t=march(p+vec3(0,.012,0),refRay,hit,47);
    if(t>0.) {
       vec3 n=calcNormal(hit);
       vec3 reflection=objectSurface(hit,n,refRay);
       float fade=exp(-t*.36);
       float rough=.38+.17*sin(p.x*9.+uTime*.4);
       col+=reflection*fade*rough;
    }
    return col;
}
void main() {
    vec2 uv=(gl_FragCoord.xy-.5*uResolution)/uResolution.y;
    // Deliberately restrained camera drift to avoid discomfort.
    uv+=vec2(.006*sin(uTime*.16),.004*cos(uTime*.13));
    vec3 ro=vec3(0.,.07,5.4);
    vec3 rd=normalize(vec3(uv*1.65,-2.2));
    vec3 col=cosmicBackdrop(uv);
    float floorT=(-1.93-ro.y)/rd.y;
    vec3 hit=vec3(0.);
    float t=march(ro,rd,hit,82);
    if(floorT>0. && (t<0. || t>floorT)){
       vec3 p=ro+rd*floorT;
       col=floorSurface(p,ro,rd);
       float distFade=clamp(2.3/length(p.xz+vec2(.79,0.)),0.,1.);
       col+=vec3(.008,.028,.05)*distFade;
    } else if(t>0.) {
       vec3 n=calcNormal(hit);
       col=objectSurface(hit,n,rd);
       // Pulsating local halo around the levitating obelisk.
       float beam=pow(max(0.,1.-abs(hit.y+1.45)*1.4),4.);
       col+=vec3(.025,.11,.17)*beam;
    }
    // Sparse animated energy ribbons crossing the cosmic field.
    float ripple=sin(uv.x*32.+uTime*1.5+sin(uv.x*9.+uTime)*1.4);
    float yy=-.12+.03*sin(uv.x*12.+uTime*.68);
    float waveform=exp(-pow((uv.y-yy)/.008,2.))*(.12+.13*abs(ripple));
    if(t<0. && (floorT<0. || floorT>12.)) col+=mix(vec3(.06,.63,.95),vec3(.45,.1,.8),smoothstep(-.4,.5,uv.x))*waveform;
    // Filmic tonemap and a subtle center-focused vignette.
    col=col/(1.+col);
    col=pow(max(col,0.),vec3(.89));
    col*=1.-.18*smoothstep(.22,1.35,length(uv));
    FragColor=vec4(col,1.);
}
""";
}
