using System;
using System.Linq;
using System.Xml.Linq;

namespace EmberArena.Editor
{
    // Android manifest-merger policy for the fully offline game. No changes
    // to other permissions, package, exported activity, or signing settings.
    public static class OfflineAndroidManifest
    {
        static readonly XNamespace Android="http://schemas.android.com/apk/res/android";
        static readonly XNamespace Tools="http://schemas.android.com/tools";
        const string Internet="android.permission.INTERNET";
        public static string Enforce(string xml,bool launcher){
            var manifest=XDocument.Parse(xml);var root=manifest.Root;
            if(root==null||root.Name.LocalName!="manifest")throw new InvalidOperationException("Expected generated Android manifest");
            var names=new[]{"uses-permission","uses-permission-sdk-23"};
            foreach(var name in names){
                foreach(var element in root.Elements(name).Where(e=>(string)e.Attribute(Android+"name")==Internet).ToArray())element.Remove();
                if(!launcher)continue;
                if(root.GetPrefixOfNamespace(Tools)==null)root.SetAttributeValue(XNamespace.Xmlns+"tools",Tools.NamespaceName);
                root.AddFirst(new XElement(name,new XAttribute(Android+"name",Internet),new XAttribute(Tools+"node","remove")));
            }
            return manifest.ToString();
        }
    }
}