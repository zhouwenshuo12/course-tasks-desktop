set -e
D=sdk/build/.NETFramework/v4.8
sdk/dotnet sdk/tasks/netcore/bincore/csc.dll -nologo -nostdlib -target:winexe -platform:anycpu -optimize+ -out:Lumi-Windows.exe -win32icon:Lumi/lumi.ico -resource:Lumi/assets/poses.png,poses.png -resource:Lumi/assets/walk.png,walk.png -resource:Lumi/assets/moods.png,moods.png -resource:Lumi/assets/details.png,details.png $(for i in mscorlib System System.Core System.Net.Http System.Windows.Forms System.Xaml System.Xml System.Runtime.Serialization WindowsBase PresentationCore PresentationFramework; do echo -r:$D/$i.dll; done) Lumi/*.cs
