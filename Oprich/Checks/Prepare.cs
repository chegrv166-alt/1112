using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Runtime.Serialization.Json;

public class Volume { public string name, sha; public int count; }
static class Prepare
{
    static int Main()
    {
        try {
            Volume[] list;
            using(var meta=File.OpenRead("Assets/catalog.json"))
                list=(Volume[])new DataContractJsonSerializer(typeof(Volume[])).ReadObject(meta);
            using(var args=new StreamWriter("obj/resources.rsp",false,Encoding.ASCII))
            {
                foreach(var source in list)
                    AppendVolume(args,source);
                if(!File.Exists("Assets/Arbat.png"))throw new FileNotFoundException("Assets/Arbat.png");
                args.WriteLine("/resource:Assets/Arbat.png,Arbat.png");
                if(!File.Exists("Assets/Yard.png"))throw new FileNotFoundException("Assets/Yard.png");
                args.WriteLine("/resource:Assets/Yard.png,Yard.png");
                args.WriteLine("/resource:Assets/Book.png,Book.png");
                args.WriteLine("/resource:Assets/Treason.png,Treason.png");
                var cuts=Directory.GetFiles("Assets/woodcuts","*.png");
                var hashes=new HashSet<string>();
                using(var sha=SHA256.Create())
                foreach(string file in cuts.OrderBy(f=>f,StringComparer.Ordinal)){
                    string name=Path.GetFileName(file);
                    if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"^[0-9]{2}-[1-5]\.png$"))
                        throw new InvalidDataException("Invalid woodcut name: "+name);
                    using(var input=File.OpenRead(file))
                        if(!hashes.Add(BitConverter.ToString(sha.ComputeHash(input))))
                            throw new InvalidDataException("Repeated woodcut: "+name);
                    args.WriteLine("/resource:"+file+",woodcut-"+name);
                }
                Console.WriteLine("OK: {0} distinct event woodcuts.",cuts.Length);
                using(var sha=SHA256.Create())
                for(int file=1;file<=5;file++)for(int side=1;side<=2;side++){
                    string name=file+"-"+side+".png";
                    string path="Assets/inquests/"+name;
                    using(var input=File.OpenRead(path))
                        if(!hashes.Add(BitConverter.ToString(sha.ComputeHash(input))))
                            throw new InvalidDataException("Repeated investigation print: "+name);
                    args.WriteLine("/resource:"+path+",inquest-"+name);
                }
                Console.WriteLine("OK: 10 distinct investigation prints.");
                var towns=Directory.GetFiles("Assets/towns","*.png");
                using(var sha=SHA256.Create())
                foreach(string file in towns.OrderBy(f=>f,StringComparer.Ordinal)){
                    var name=Path.GetFileName(file);
                    if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"^[a-z-]+\.png$"))
                        throw new InvalidDataException("Invalid town print name: "+name);
                    using(var input=File.OpenRead(file))
                        if(!hashes.Add(BitConverter.ToString(sha.ComputeHash(input))))
                            throw new InvalidDataException("Repeated town print: "+name);
                    args.WriteLine("/resource:"+file+",town-"+name);
                }
                Console.WriteLine("OK: {0} distinct town prints.",towns.Length);
            }
            Console.WriteLine("OK: {0} complete illustrations, SHA-256 verified.",list.Length);
            return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }

    static void AppendVolume(StreamWriter args,Volume source)
    {
        if(!System.Text.RegularExpressions.Regex.IsMatch(source.name,"^[a-z0-9_-]+$"))throw new InvalidDataException("Invalid asset name");
        string output="obj/"+source.name+".jpg";
        using(var dst=File.Create(output))
            for(int i=1;i<=source.count;i++)
                using(var part=File.OpenRead("Assets/"+source.name+"/"+i.ToString("D3")+".part")) part.CopyTo(dst);
        using(var input=File.OpenRead(output))
        using(var sha=SHA256.Create()){
            string actual=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
            if(actual!=source.sha)throw new InvalidDataException("Asset checksum failure: "+source.name);
        }
        args.WriteLine("/resource:"+output+","+source.name+".jpg");
    }
}
