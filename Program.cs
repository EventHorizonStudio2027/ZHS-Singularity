using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ZHSSingularity;
internal static class Program {
 [STAThread] public static void Main(string[] args) {
  string arg=args.Length>0?args[0].ToLowerInvariant():"/s";
  if(arg.StartsWith("/p")) return;
  string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ZHS-Singularity","video.mp4");
  if(arg.StartsWith("/c")) { MessageBox.Show("Replace the video at:\n"+path,"ZHS Singularity"); return; }
  if(!File.Exists(path)){ MessageBox.Show("Video missing: "+path,"ZHS Singularity"); return; }
  var app=new Application();
  var w=new Window { WindowStyle=WindowStyle.None, ResizeMode=ResizeMode.NoResize, WindowState=WindowState.Maximized, Topmost=true, ShowInTaskbar=false, Background=Brushes.Black, Cursor=Cursors.None };
  var media=new MediaElement { LoadedBehavior=MediaState.Manual, UnloadedBehavior=MediaState.Manual, Stretch=Stretch.Uniform, IsMuted=true, Source=new Uri(path) };
  w.Content=media;
  media.MediaEnded+=(s,e)=>{media.Position=TimeSpan.Zero;media.Play();};
  media.MediaFailed+=(s,e)=>{MessageBox.Show(e.ErrorException.Message,"Video playback failed");w.Close();};
  var start=DateTime.UtcNow; Point? origin=null;
  w.Loaded+=(s,e)=>{media.Play();w.Activate();w.Focus();};
  w.PreviewKeyDown+=(s,e)=>w.Close();
  w.PreviewMouseDown+=(s,e)=>w.Close();
  w.PreviewMouseMove+=(s,e)=>{var p=e.GetPosition(w);if((DateTime.UtcNow-start).TotalSeconds<1||origin==null){origin=p;return;} if((p-origin.Value).Length>8)w.Close();};
  w.Closed+=(s,e)=>media.Close();
  app.Run(w);
 }
}
