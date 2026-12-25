using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>LOAD1: the mesh sharing at build time. Reflection, because an asmdef cannot reference the predefined editor assembly.</summary>
public sealed class Load1DedupTests
{
    static object Call(string name, params object[] args)
    {
        Type t = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "Assembly-CSharp-Editor").GetType("BuildMeshDedup", true);
        return t.GetMethod(name, BindingFlags.Public | BindingFlags.Static).Invoke(null, args);
    }

    static KeyValuePair<string, string> File_(string path, string name, string data) { return new KeyValuePair<string, string>(path, "--- !u!43 &4300000\nMesh:\n  m_Name: " + name + "\n  data: " + data + "\n"); }

    [Test]
    public void OnlyEqualDataIsShared()
    {
        var map = (Dictionary<string, string>)Call("MapOf", (IEnumerable<KeyValuePair<string, string>>)new[] { File_("b", "teal", "1"), File_("a", "red", "1"), File_("c", "red", "2") });
        CollectionAssert.AreEqual(new[] { "b" }, map.Keys);
        Assert.AreEqual("a", map["b"]);
    }

    [Test]
    public void HubAndOverlayAreLeftAlone()
    {
        Assert.IsTrue((bool)Call("Covers", "Assets/World/Scenes/Place_Coffee12.unity"));
        Assert.IsFalse((bool)Call("Covers", "Assets/World/Scenes/Hub12.unity"));
        Assert.IsFalse((bool)Call("Covers", "Assets/World/Season/Christmas/Hub12_Xmas.unity"));
    }

    [Test]
    public void SharedMeshesReallyAreTheSame()
    {
        var map = (Dictionary<string, string>)Call("ProjectMap");
        Assert.Greater(map.Count, 0);
        foreach (var kv in map)
        {
            Mesh a = AssetDatabase.LoadAssetAtPath<Mesh>(kv.Key), b = AssetDatabase.LoadAssetAtPath<Mesh>(kv.Value);
            Assert.AreEqual(a.vertexCount, b.vertexCount, kv.Key);
            Assert.AreEqual(a.bounds, b.bounds, kv.Key);
            CollectionAssert.AreEqual(a.vertices, b.vertices, kv.Key);
            CollectionAssert.AreEqual(a.triangles, b.triangles, kv.Key);
            CollectionAssert.AreEqual(a.uv, b.uv, kv.Key);
            CollectionAssert.AreEqual(a.uv2, b.uv2, kv.Key);
        }
    }
}
