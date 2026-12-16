using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PCL.Core.IO.Net.Http;

namespace PCL.Core.Test.Network;

[TestClass]
public class MirrorUrlRewriterTest
{
    private static readonly HashSet<string> BmclapiHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "bmclapi2.bangbang93.com",
        "bmclapi.bangbang93.com"
    };

    [TestMethod]
    public void RewritesBmclapiHostToCustomMirror()
    {
        var source = new Uri("https://bmclapi2.bangbang93.com/mc/game/version_manifest.json");
        var result = MirrorUrlRewriter.RewriteForHosts(source, "https://mirror.example.com", BmclapiHosts);
        Assert.IsNotNull(result);
        Assert.AreEqual("https://mirror.example.com/mc/game/version_manifest.json", result.ToString());
    }

    [TestMethod]
    public void KeepsCustomMirrorBasePathAndQuery()
    {
        var source = new Uri("https://bmclapi2.bangbang93.com/assets/ab/cd?x=1");
        var result = MirrorUrlRewriter.RewriteForHosts(source, "https://mirror.example.com/bmclapi/", BmclapiHosts);
        Assert.IsNotNull(result);
        Assert.AreEqual("https://mirror.example.com/bmclapi/assets/ab/cd?x=1", result.ToString());
    }

    [TestMethod]
    public void DoesNotRewriteOtherHosts()
    {
        var source = new Uri("https://piston-meta.mojang.com/mc/game/version_manifest_v2.json");
        var result = MirrorUrlRewriter.RewriteForHosts(source, "https://mirror.example.com", BmclapiHosts);
        Assert.IsNull(result);
    }

    [TestMethod]
    public void RejectsInvalidMirrorBase()
    {
        var source = new Uri("https://bmclapi2.bangbang93.com/mc/game/version_manifest.json");
        Assert.IsNull(MirrorUrlRewriter.RewriteForHosts(source, "mirror.example.com", BmclapiHosts));
        Assert.IsNull(MirrorUrlRewriter.RewriteForHosts(source, "ftp://mirror.example.com", BmclapiHosts));
        Assert.IsNull(MirrorUrlRewriter.RewriteForHosts(source, "https://mirror.example.com?x=1", BmclapiHosts));
    }
}
