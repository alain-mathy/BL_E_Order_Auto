using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Components.Web;
using System.Security.Claims;

namespace BL_E_Order_Auto.Security
{
    /// <summary>
    /// Custom server-side authentication state provider that persists the authentication state 
    /// into the page layout so that it can be read by the WebAssembly client during hydration.
    /// </summary>
    public class PersistingServerAuthenticationStateProvider : ServerAuthenticationStateProvider, IDisposable
    {
        private readonly PersistentComponentState _state;
        private readonly PersistingComponentStateSubscription _subscription;
        private Task<AuthenticationState>? _authenticationStateTask;

        public PersistingServerAuthenticationStateProvider(PersistentComponentState state)
        {
            _state = state;
            AuthenticationStateChanged += OnAuthenticationStateChanged;
            _subscription = _state.RegisterOnPersisting(OnPersistingAsync, RenderMode.InteractiveAuto);
        }

        private void OnAuthenticationStateChanged(Task<AuthenticationState> task)
        {
            _authenticationStateTask = task;
        }

        private async Task OnPersistingAsync()
        {
            if (_authenticationStateTask is null)
            {
                return;
            }

            var authenticationState = await _authenticationStateTask;
            var principal = authenticationState.User;

            if (principal.Identity?.IsAuthenticated == true)
            {
                var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var email = principal.FindFirst(ClaimTypes.Email)?.Value;
                var firstName = principal.FindFirst(ClaimTypes.GivenName)?.Value;
                var lastName = principal.FindFirst(ClaimTypes.Surname)?.Value;
                var role = principal.FindFirst(ClaimTypes.Role)?.Value;

                // Optional: Create a lightweight UserSessionDto class or anonymous structure to pass down
                if (userId != null && email != null)
                {
                    var userInfo = new Dictionary<string, string?>
                {
                    { "UserId", userId },
                    { "Email", email },
                    { "FirstName", firstName },
                    { "LastName", lastName },
                    { "Role", role }
                };

                    // Persist the user state into the unique Blazor storage key
                    _state.PersistAsJson("AuthenticationStateInfo", userInfo);
                }
            }
        }

        public void Dispose()
        {
            _subscription.Dispose();
            AuthenticationStateChanged -= OnAuthenticationStateChanged;
            GC.SuppressFinalize(this);
        }
    }
}
