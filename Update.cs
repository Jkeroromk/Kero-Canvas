using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

internal static class Updates {
    internal const string AppFile = "Kero Canvas.exe";
    const string Repo = "Jkeroromk/Kero-Canvas";
    const string Zip = "Kero-Canvas-win-x64.zip";
    const int Limit = 32 * 1024 * 1024;
    static readonly string[] Files = {
        "WebView2Loader.dll", "Microsoft.Web.WebView2.Core.dll",
        "Microsoft.Web.WebView2.WinForms.dll", "LICENSE.txt", "NOTICE.txt",
        "Kero-Canvas-LICENSE.txt", "README.md", AppFile
    };
    internal class Release {
        public string tag_name {get;set;}
        public bool draft {get;set;}
        public bool prerelease {get;set;}
        public Asset[] assets {get;set;}
    }
    internal class Asset {
        public string name {get;set;}
        public string digest {get;set;}
        public long size {get;set;}
    }
    internal static Version Current {get{return Assembly.GetExecutingAssembly().GetName().Version;}}
    internal static string Label {get{return "v"+Current.ToString(3);}}
    internal static Version Parse(string tag) {
        Version version;
        if (!Regex.IsMatch(tag ?? "", @"^v(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)\z") ||
            !Version.TryParse(tag.Substring(1)+".0",out version)) throw new InvalidDataException("版本号无效。");
        return version;
    }
    static byte[] Get(string url,int limit) {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        using (var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false})) {
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Kero-Canvas/"+Current.ToString(3));
            client.Timeout=TimeSpan.FromSeconds(25);
            client.MaxResponseContentBufferSize=limit;
            var uri=new Uri(url);
            for(int i=0;i<4;i++) {
                if(uri.Scheme!="https" || !uri.IsDefaultPort ||
                   !(uri.Host=="api.github.com" || uri.Host=="github.com" || uri.Host=="release-assets.githubusercontent.com" || uri.Host=="objects.githubusercontent.com"))
                    throw new InvalidDataException("下载来源无效。");
                using(var r=client.GetAsync(uri).GetAwaiter().GetResult()){
                    if((int)r.StatusCode/100==3 && r.Headers.Location!=null){
                        uri=new Uri(uri,r.Headers.Location);
                        continue;
                    }
                    r.EnsureSuccessStatusCode();
                    return r.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
                }
            }
            throw new InvalidDataException("重定向过多。");
        }
    }
    internal static Release Latest() {
        var json=System.Text.Encoding.UTF8.GetString(Get("https://api.github.com/repos/"+Repo+"/releases/latest",1024*1024));
        var release=new JavaScriptSerializer().Deserialize<Release>(json);
        if(release==null || release.draft || release.prerelease)throw new InvalidDataException("没有可用的正式版。");
        Parse(release.tag_name);
        return release;
    }
    internal static string Hash(byte[] bytes) {
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
    }
    internal static byte[] Download(Release release) {
        Parse(release.tag_name);
        var asset=Array.Find(release.assets,a=>a.name==Zip);
        if(asset==null || asset.size<=0 || asset.size>Limit || !Regex.IsMatch(asset.digest??"",@"^sha256:[0-9a-f]{64}\z"))
            throw new InvalidDataException("发布包或校验信息不完整。");
        var bytes=Get("https://github.com/"+Repo+"/releases/download/"+release.tag_name+"/"+Zip,Limit);
        if(bytes.Length!=asset.size || "sha256:"+Hash(bytes)!=asset.digest)
            throw new InvalidDataException("安装包 SHA-256 校验失败。");
        return bytes;
    }
    internal static void Install(string root,byte[] bytes,Version version) {
        if(version<=Current)throw new InvalidDataException("禁止安装旧版本。");
        string stage=Path.Combine(root,".kero-update-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        var changed=new Stack<string>();
        bool preserve=false;
        try {
            using(var archive=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read)){
                var required=new HashSet<string>(Files);
                long remaining=Limit*2;
                foreach(var entry in archive.Entries){
                    if(!required.Remove(entry.FullName) || entry.Length<=0 || entry.Length>remaining)
                        throw new InvalidDataException("安装包内容无效。");
                    remaining-=entry.Length;
                    using(var input=entry.Open())
                    using(var output=File.Open(Path.Combine(stage,entry.FullName),FileMode.CreateNew)){
                        byte[] buffer=new byte[65536];
                        int n;
                        while((n=input.Read(buffer,0,buffer.Length))>0){
                            if(output.Length+n>entry.Length)throw new InvalidDataException();
                            output.Write(buffer,0,n);
                        }
                        if(output.Length!=entry.Length)throw new InvalidDataException();
                    }
                }
                if(required.Count!=0)throw new InvalidDataException("安装包缺少必要文件。");
            }
            if(AssemblyName.GetAssemblyName(Path.Combine(stage,AppFile)).Version!=version)
                throw new InvalidDataException("安装包版本与发布版本不一致。");
            foreach(string file in Files){
                var target=Path.Combine(root,file);
                var incoming=Path.Combine(stage,file);
                if(File.Exists(target)){
                    if(Hash(File.ReadAllBytes(target))==Hash(File.ReadAllBytes(incoming)))continue;
                    File.Replace(incoming,target,incoming+".bak");
                }else File.Move(incoming,target);
                changed.Push(file);
            }
        }catch{
            while(changed.Count>0){
                string file=changed.Pop(), target=Path.Combine(root,file),backup=Path.Combine(stage,file+".bak");
                try{
                    if(File.Exists(backup))File.Replace(backup,target,null);
                    else File.Delete(target);
                }catch{preserve=true;}
            }
            if(preserve)throw new IOException("回退未完成，已保留备份："+stage);
            throw;
        }finally{
            if(!preserve)try{Directory.Delete(stage,true);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
