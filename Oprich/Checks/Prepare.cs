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
            foreach(var source in list)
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
            Console.WriteLine("OK: {0} complete illustrations, SHA-256 verified.",list.Length);
            return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
}
