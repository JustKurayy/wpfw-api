using System.Net.Http.Json;

namespace WpfwApi.Tests.Infrastructure;

internal sealed class AntiforgeryHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get)
        {
            using var tokenRequest = new HttpRequestMessage(HttpMethod.Get, new Uri(request.RequestUri!, "/api/security/csrf"));
            using var response = await base.SendAsync(tokenRequest, cancellationToken);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
            var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
            request.Headers.Add("X-CSRF-TOKEN", token!.Token);
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private sealed record TokenResponse(string Token);
}
