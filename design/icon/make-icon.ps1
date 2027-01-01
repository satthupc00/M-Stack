# Xuat bo icon tu 2 file logo goc. Chay: powershell -File make-icon.ps1
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.IO; using System.Runtime.InteropServices;
public static class Ico {
  // giu lai khoi lon nhat (bo cac cham vun quanh vien), cat sat, dat vao khung vuong
  public static Bitmap Clean(string f, double fill) {
    Bitmap b; using (var s = new Bitmap(f)) b = s.Clone(new Rectangle(0,0,s.Width,s.Height), PixelFormat.Format32bppArgb);
    int w=b.Width,h=b.Height; var d=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb); var p=new int[w*h]; Marshal.Copy(d.Scan0,p,0,p.Length);
    var id=new int[w*h]; int n=0,best=0,bc=0; var q=new Stack<int>();
    for(int i=0;i<p.Length;i++){ if(id[i]!=0||((p[i]>>24)&255)<128) continue; n++; int c=0; q.Push(i); id[i]=n; while(q.Count>0){int k=q.Pop();c++;int x=k%w,y=k/w; if(x>0)T(k-1,p,id,n,q); if(x<w-1)T(k+1,p,id,n,q); if(y>0)T(k-w,p,id,n,q); if(y<h-1)T(k+w,p,id,n,q);} if(c>bc){bc=c;best=n;} }
    // mo hinh thai (erode roi dilate) de got gai o vien
    var m=new bool[w*h]; for(int i=0;i<m.Length;i++) m[i]=id[i]==best;
    var e=Morph(m,w,h,4,false); var o=Morph(e,w,h,4,true);
    int x0=w,y0=h,x1=0,y1=0;
    for(int y=0;y<h;y++)for(int x=0;x<w;x++){int i=y*w+x; if(!(m[i]&&o[i])){p[i]=0;continue;} p[i]=unchecked((int)0xFF000000)|(p[i]&0xFFFFFF); if(x<x0)x0=x;if(x>x1)x1=x;if(y<y0)y0=y;if(y>y1)y1=y;}
    Marshal.Copy(p,0,d.Scan0,p.Length); b.UnlockBits(d);
    int S=1024; double kx=fill*S/Math.Max(x1-x0+1,y1-y0+1); var r=new Bitmap(S,S,PixelFormat.Format32bppArgb);
    using(var g=Graphics.FromImage(r)){Q(g); float W=(float)((x1-x0+1)*kx),H=(float)((y1-y0+1)*kx); g.DrawImage(b,new RectangleF((S-W)/2,(S-H)/2,W,H),new RectangleF(x0,y0,x1-x0+1,y1-y0+1),GraphicsUnit.Pixel);} b.Dispose(); return r;
  }
  static void T(int k,int[] p,int[] id,int n,Stack<int> q){ if(id[k]==0&&((p[k]>>24)&255)>=128){id[k]=n;q.Push(k);} }
  static bool[] Morph(bool[] m,int w,int h,int r,bool grow){ var a=new bool[w*h]; var off=new List<int[]>(); for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++) if(x*x+y*y<=r*r) off.Add(new[]{x,y});
    for(int y=0;y<h;y++)for(int x=0;x<w;x++){ bool v=!grow; foreach(var o in off){int X=x+o[0],Y=y+o[1]; bool t=X>=0&&Y>=0&&X<w&&Y<h&&m[Y*w+X]; if(grow?t:!t){v=grow;break;}} a[y*w+x]=v;} return a; }
  static void Q(Graphics g){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.CompositingQuality=CompositingQuality.HighQuality;}
  public static Bitmap Size(Bitmap s,int n){ Bitmap c=s; bool own=false; while(c.Width/2>=n*2){ var t=new Bitmap(c.Width/2,c.Height/2,PixelFormat.Format32bppArgb); using(var g=Graphics.FromImage(t)){Q(g);g.DrawImage(c,0,0,t.Width,t.Height);} if(own)c.Dispose(); c=t; own=true; }
    var r=new Bitmap(n,n,PixelFormat.Format32bppArgb); using(var g=Graphics.FromImage(r)){Q(g);using(var ia=new ImageAttributes()){ia.SetWrapMode(WrapMode.TileFlipXY);g.DrawImage(c,new Rectangle(0,0,n,n),0,0,c.Width,c.Height,GraphicsUnit.Pixel,ia);}} if(own)c.Dispose(); return r; }
  public static void Save(Bitmap[] a,string f){ var l=new List<byte[]>(); foreach(var b in a){var m=new MemoryStream();b.Save(m,ImageFormat.Png);l.Add(m.ToArray());}
    using(var w=new BinaryWriter(File.Create(f))){w.Write((short)0);w.Write((short)1);w.Write((short)a.Length);int o=6+16*a.Length;for(int i=0;i<a.Length;i++){int n=a[i].Width;w.Write((byte)(n>255?0:n));w.Write((byte)(n>255?0:n));w.Write((short)0);w.Write((short)1);w.Write((short)32);w.Write(l[i].Length);w.Write(o);o+=l[i].Length;}foreach(var b in l)w.Write(b);} }
  public static void Sheet(Bitmap[] a,string f){ var r=new Bitmap(760,330); using(var g=Graphics.FromImage(r)){g.FillRectangle(new SolidBrush(Color.FromArgb(31,33,38)),0,0,760,165);g.FillRectangle(new SolidBrush(Color.FromArgb(238,240,243)),0,165,760,165);g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;for(int k=0;k<2;k++){int x=10;foreach(var b in a){if(b.Width>64)continue;g.DrawImage(b,x,20+k*165,b.Width,b.Height);if(b.Width<=32)g.DrawImage(b,x+b.Width+6,20+k*165,b.Width*3,b.Height*3);x+=b.Width+(b.Width<=32?b.Width*3+16:14);}}} r.Save(f,ImageFormat.Png); }
}
'@
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent (Split-Path -Parent $here)
$big = [Ico]::Clean((Join-Path $here 'source-logo.png'), 0.97)
$small = [Ico]::Clean((Join-Path $here 'source-logo-small.png'), 1.0)
$all = @(); foreach ($n in 16,20,24,32) { $all += [Ico]::Size($small, $n) }; foreach ($n in 40,48,64,128,256) { $all += [Ico]::Size($big, $n) }
New-Item -ItemType Directory -Force (Join-Path $root 'build') | Out-Null
$big.Save((Join-Path $root 'build\icon-1024.png'))
([Ico]::Size($big, 512)).Save((Join-Path $root 'build\icon.png'))
[Ico]::Save($all, (Join-Path $root 'build\icon.ico'))
Copy-Item (Join-Path $root 'build\icon.ico') (Join-Path $root 'src\MStack\wwwroot\app.ico') -Force
([Ico]::Size($big, 136)).Save((Join-Path $root 'src\MStack\wwwroot\logo.png'))
New-Item -ItemType Directory -Force (Join-Path $root 'test-out') | Out-Null
[Ico]::Sheet($all, (Join-Path $root 'test-out\icon-sheet.png'))
