using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;

class UpdateTests {
    static void Assert(bool ok){if(!ok)throw new Exception("Update assertion failed");}
    static void Main(string[] args){
        if(args.Length==0){
            var release=Updates.Latest();
            var download=Updates.Download(release);
            Console.WriteLine("GitHub download verified "+release.tag_name+" "+download.Length);
            return;
        }
        var version=AssemblyName.GetAssemblyName(Path.Combine("dist",Updates.AppFile)).Version;
        Assert(Updates.Parse("v0.1.10")>Updates.Parse("v0.1.9"));
        Assert(Updates.Parse("v0.1.10")<Updates.Parse("v0.2.0"));
        try{Updates.Parse("v0.2.0-rc");Assert(false);}catch(InvalidDataException){}
        var zip=File.ReadAllBytes(args[0]);
        string root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"kero-test-"+Guid.NewGuid().ToString("N"))).FullName;
        try{
            string app=Path.Combine(root,Updates.AppFile),doc=Path.Combine(root,"README.md");
            File.WriteAllText(app,"old");
            File.WriteAllText(doc,"old notes");
            File.WriteAllText(Path.Combine(root,"personal.txt"),"untouched");
            try{Updates.Install(root,new byte[4],version);Assert(false);}catch(InvalidDataException){}
            try{Updates.Install(root,zip,new Version(90,1,2,0));Assert(false);}catch(InvalidDataException){}
            using(var stream=new MemoryStream()){
                using(var z=new ZipArchive(stream,ZipArchiveMode.Create,true))
                    using(var w=new StreamWriter(z.CreateEntry("../evil").Open()))w.Write("bad");
                try{Updates.Install(root,stream.ToArray(),version);Assert(false);}catch(InvalidDataException){}
            }
            using(var locked=File.Open(app,FileMode.Open,FileAccess.Read,FileShare.None)){
                try{Updates.Install(root,zip,version);Assert(false);}catch(IOException){}
            }
            Assert(File.ReadAllText(doc)=="old notes" && File.ReadAllText(app)=="old");
            Assert(Directory.GetFiles(root).Length==3);
            Updates.Install(root,zip,version);
            Assert(File.ReadAllText(Path.Combine(root,"personal.txt"))=="untouched");
            Assert(AssemblyName.GetAssemblyName(app).Version==version);
            Console.WriteLine("Upgrade validation, rollback and install passed: "+version);
        }finally{Directory.Delete(root,true);}
    }
}
