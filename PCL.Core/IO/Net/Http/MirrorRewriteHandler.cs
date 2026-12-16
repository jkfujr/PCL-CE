using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using PCL.Core.App;

namespace PCL.Core.IO.Net.Http;

/// <summary>
/// 将内置镜像源请求重写到用户配置的自建镜像地址。
/// 仅重写 BMCLAPI 与 MCIM 域名，官方源和其他 API 请求保持不变。
/// </summary>
public static class MirrorUrlRewriter
{
    private static readonly HashSet<string> BmclapiHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "bmclapi2.bangbang93.com",
        "bmclapi.bangbang93.com"
    };

    private static readonly HashSet<string> McimHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "mod.mcimirror.top"
    };

    /// <summary>判断自定义镜像地址是否为空或合法（http/https，且不含查询与片段）。</summary>
    public static bool IsValidMirrorBase(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return true;
        return Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
               && !string.IsNullOrWhiteSpace(uri.Host)
               && string.IsNullOrEmpty(uri.Query)
               && string.IsNullOrEmpty(uri.Fragment);
    }

    /// <summary>按当前配置重写请求地址；不需要重写时返回 <see langword="null" />。</summary>
    public static Uri? Rewrite(Uri source)
    {
        return TryRewrite(source, Config.Download.CustomBmclapiMirror, BmclapiHosts)
               ?? TryRewrite(source, Config.Download.CustomMcimMirror, McimHosts);
    }

    /// <summary>用指定镜像基址重写 URL，供内部与测试调用。</summary>
    public static Uri? RewriteForHosts(Uri source, string? mirrorBase, IReadOnlySet<string> hosts)
    {
        if (string.IsNullOrWhiteSpace(mirrorBase) || !hosts.Contains(source.Host)) return null;

        if (!Uri.TryCreate(mirrorBase.Trim(), UriKind.Absolute, out var baseUri)
            || (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrWhiteSpace(baseUri.Host)
            || !string.IsNullOrEmpty(baseUri.Query)
            || !string.IsNullOrEmpty(baseUri.Fragment))
            return null;

        var basePath = baseUri.AbsolutePath.TrimEnd('/');
        var target = $"{baseUri.Scheme}://{baseUri.Authority}{basePath}{source.PathAndQuery}";
        return Uri.TryCreate(target, UriKind.Absolute, out var rewritten) ? rewritten : null;
    }

    private static Uri? TryRewrite(Uri source, string? mirrorBase, IReadOnlySet<string> hosts)
    {
        return RewriteForHosts(source, mirrorBase, hosts);
    }
}

/// <summary>请求发出前将镜像域名替换为自定义镜像地址。</summary>
internal sealed class MirrorRewriteHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.RequestUri is { } uri
            && MirrorUrlRewriter.Rewrite(uri) is { } rewritten)
            request.RequestUri = rewritten;

        return base.SendAsync(request, cancellationToken);
    }
}
