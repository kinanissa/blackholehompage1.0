$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force work,outputs | Out-Null
$f='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$m='C:\Windows\System32\WinMetadata'
& "$f\csc.exe" /nologo /r:"$m\Windows.Devices.winmd" /r:"$m\Windows.Networking.winmd" /r:"$m\Windows.Security.winmd" /r:"$f\System.Management.dll" /platform:anycpu32bitpreferred /r:"$m\Windows.ApplicationModel.winmd" /r:"$m\Windows.UI.winmd" /r:"$f\System.Collections.dll" /r:"$f\System.ObjectModel.dll" /r:"$f\WPF\UIAutomationClient.dll" /r:"$f\WPF\UIAutomationTypes.dll" /r:"$f\WPF\WindowsBase.dll" /r:"$f\System.Threading.Tasks.dll" /r:"$f\System.Runtime.dll" /target:winexe /optimize+ /r:"$f\System.Runtime.WindowsRuntime.dll" /r:"$f\System.Runtime.InteropServices.WindowsRuntime.dll" /r:"$m\Windows.Media.winmd" /r:"$m\Windows.Foundation.winmd" /out:work\Island.exe Island.cs
if($LASTEXITCODE -ne 0){exit 1}

$ErrorActionPreference='Stop'
@'
<Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10" xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10" xmlns:rescap="http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities" xmlns:uap3="http://schemas.microsoft.com/appx/manifest/uap/windows10/3" IgnorableNamespaces="uap rescap uap3">
<Identity Name="BlackholeHompage.IslandPreview" ProcessorArchitecture="neutral" Publisher="CN=BlackholeHompage, OID.2.25.311729368913984317654407730594956997722=1" Version="1.0.37.0"/>
<Properties><DisplayName>Blackhole Island Preview</DisplayName><PublisherDisplayName>BlackholeHompage</PublisherDisplayName><Logo>Store.png</Logo></Properties>
<Dependencies><TargetDeviceFamily Name="Windows.Desktop" MinVersion="10.0.22000.0" MaxVersionTested="10.0.26100.0"/></Dependencies>
<Resources><Resource Language="en-us"/></Resources>
<Applications><Application Id="Island" Executable="Island.exe" EntryPoint="Windows.FullTrustApplication"><uap:VisualElements DisplayName="Blackhole Island Preview" Description="Windows activity island" BackgroundColor="transparent" Square150x150Logo="Large.png" Square44x44Logo="Small.png"/></Application></Applications>
<Capabilities><uap3:Capability Name="userNotificationListener"/><rescap:Capability Name="runFullTrust"/><DeviceCapability Name="wiFiControl"/></Capabilities></Package>
'@ | Set-Content -Encoding UTF8 work\AppxManifest.xml
@'
using System;
using System.IO;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
[ComImport,Guid("5842a140-ff9f-4166-8f5c-62f5b7b0c781")]class Appx{}
[ComImport,Guid("beb94909-e451-438b-b5a7-d79e767b75d8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Factory{void CreatePackageWriter(IStream file,ref Options options,out Writer writer);}
[StructLayout(LayoutKind.Sequential)]struct Options{public int zip64;public IntPtr uri;}
[ComImport,Guid("9099E33B-246F-41E4-881A-008EB613F858"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Writer{void Add([MarshalAs(UnmanagedType.LPWStr)]string name,[MarshalAs(UnmanagedType.LPWStr)]string type,int compression,IStream input);void Close(IStream manifest);}
class Pack{
[DllImport("shlwapi.dll",CharSet=CharSet.Unicode,PreserveSig=false)]static extern void SHCreateStreamOnFileEx(string path,int mode,int attr,bool create,IntPtr template,out IStream file);
static IStream Open(string path,bool write=false){IStream file;SHCreateStreamOnFileEx(Path.GetFullPath(path),write?0x1012:0x20,0,write,IntPtr.Zero,out file);return file;}
[DllImport("urlmon.dll",CharSet=CharSet.Unicode,PreserveSig=false)]static extern void CreateUri(string uri,int flags,IntPtr reserved,out IntPtr result);
static void Main(){
try{
Factory f=(Factory)new Appx();Writer w;Options opts=new Options();var dest=Open("outputs/BlackholeIsland-1.0.37.msix",true);CreateUri("http://www.w3.org/2001/04/xmlenc#sha256",0,IntPtr.Zero,out opts.uri);f.CreatePackageWriter(dest,ref opts,out w);
foreach(string name in new[]{"Island.exe","Small.png","Store.png","Large.png"}){
if(name.EndsWith("png")){
int n=name=="Small.png"?44:name=="Store.png"?50:150;
using(Bitmap b=new Bitmap(n,n))using(Graphics g=Graphics.FromImage(b)){g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.Clear(Color.FromArgb(15,16,21));g.FillEllipse(Brushes.Aquamarine,n*.13f,n*.31f,n*.74f,n*.38f);g.FillEllipse(Brushes.Black,n*.28f,n*.28f,n*.44f,n*.44f);b.Save("work/"+name,System.Drawing.Imaging.ImageFormat.Png);}}
w.Add(name,name.EndsWith("png")?"image/png":"application/octet-stream",0,Open("work/"+name));}
w.Close(Open("work/AppxManifest.xml"));dest.Commit(0);Console.WriteLine("Closed package");
}catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}
}}
'@ | Set-Content work\Pack.cs
& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /out:work\Pack.exe work\Pack.cs
.\work\Pack.exe
if($LASTEXITCODE -ne 0){throw 'Packaging failed'}


