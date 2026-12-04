using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace BL_E_Order_Auto.Client.Security
{
    /// <summary>
    /// Client-side authentication state provider that hydrates the user identity from the persisted 
    /// state provided by the server during the initial prerendering phase.
    /// </summary>
    public class PersistentClientAuthenticationStateProvider : AuthenticationStateProvider
    {
        private static readonly Task<AuthenticationState> UnauthenticatedState =
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));

        private readonly Task<AuthenticationState> _authenticationStateTask = UnauthenticatedState;

        /// <summary>
        /// Initializes a new instance of the <see cref="PersistentClientAuthenticationStateProvider"/> class.
        /// </summary>
        /// <param name="state">The persistent component state provider to extract shared metadata from.</param>
        public PersistentClientAuthenticationStateProvider(PersistentComponentState state)
        {
            if (!state.TryTakeFromJson<Dictionary<string, string?>>("AuthenticationStateInfo", out var userInfo) || userInfo is null)
            {
                return;
            }

            var userId = userInfo["UserId"];
            var email = userInfo["Email"];
            var firstName = userInfo["FirstName"];
            var lastName = userInfo["LastName"];
            var role = userInfo["Role"];

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(email))
            {
                return;
            }

            var displayName = !string.IsNullOrEmpty(firstName) && !string.IsNullOrEmpty(lastName)
                ? $"{firstName} {lastName}"
                : email;

                        var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId),
                new(ClaimTypes.Name, displayName),
                new(ClaimTypes.Email, email)
            };

            if (!string.IsNullOrEmpty(firstName)) claims.Add(new Claim(ClaimTypes.GivenName, firstName));
            if (!string.IsNullOrEmpty(lastName)) claims.Add(new Claim(ClaimTypes.Surname, lastName));
            if (!string.IsNullOrEmpty(role)) claims.Add(new Claim(ClaimTypes.Role, role));

            // Explicitly specify ClaimTypes.Name and ClaimTypes.Role for Identity.Name and IsInRole()
            var identity = new ClaimsIdentity(claims, "CustomAuthType", ClaimTypes.Name, ClaimTypes.Role);
            var principal = new ClaimsPrincipal(identity);

            _authenticationStateTask = Task.FromResult(new AuthenticationState(principal));
        }

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => _authenticationStateTask;
    }
}
