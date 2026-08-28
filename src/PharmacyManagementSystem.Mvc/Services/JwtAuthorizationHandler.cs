using System.Net;
using System.Net.Http.Headers;

namespace PharmacyManagementSystem.Mvc.Services;

public sealed class JwtAuthorizationHandler : DelegatingHandler
{
    private readonly ITokenStorageService _tokenStorage;

    public JwtAuthorizationHandler(ITokenStorageService tokenStorage)
    {
        _tokenStorage = tokenStorage;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var token = _tokenStorage.GetToken();
        if (!string.IsNullOrWhiteSpace(token) && !_tokenStorage.IsExpired())
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized &&
            request.Headers.Authorization is not null)
        {
            throw new ApiUnauthorizedException();
        }

        return response;
    }
}
