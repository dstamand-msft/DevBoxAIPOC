using Azure.Core;
using Azure.Core.Pipeline;

namespace AgentWithFunctionTool;

class ApiVersionSelectorPolicy : HttpPipelinePolicy
{
    private readonly string _apiVersion;

    public ApiVersionSelectorPolicy(string apiVersion)
    {
        _apiVersion = apiVersion;
    }

    public override void Process(HttpMessage message, ReadOnlyMemory<HttpPipelinePolicy> pipeline)
    {
        SetApiVersion(message);
        ProcessNext(message, pipeline);
    }

    public override ValueTask ProcessAsync(HttpMessage message, ReadOnlyMemory<HttpPipelinePolicy> pipeline)
    {
        SetApiVersion(message);
        return ProcessNextAsync(message, pipeline);
    }

    private void SetApiVersion(HttpMessage message)
    {
        var uriBuilder = new UriBuilder(message.Request.Uri.ToUri());
        var query = System.Web.HttpUtility.ParseQueryString(uriBuilder.Query);
        query["api-version"] = _apiVersion;
        uriBuilder.Query = query.ToString();
        message.Request.Uri.Reset(uriBuilder.Uri);
    }
}