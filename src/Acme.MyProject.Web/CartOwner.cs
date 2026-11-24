using Microsoft.AspNetCore.Http;
using System;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;

namespace Acme.MyProject.Web
{
    public class CartOwner : ICartOwner, ITransientDependency
    {
        private const string CookieName = "GuestCartId";
        private const string CreatedKey = "GuestCartId.Created";
        private const string ClearedKey = "GuestCartId.Cleared";

        private readonly IHttpContextAccessor _http;
        private readonly ICurrentUser _currentUser;

        public CartOwner(IHttpContextAccessor http, ICurrentUser currentUser)
        {
            _http = http;
            _currentUser = currentUser;
        }

        public bool IsAuthenticated => _currentUser.IsAuthenticated;

        public Guid? GetGuestId()
        {
            var ctx = _http.HttpContext;
            if (ctx == null || ctx.Items.ContainsKey(ClearedKey))
            {
                return null;
            }
            if (ctx.Items.TryGetValue(CreatedKey, out var created) && created is Guid createdId)
            {
                return createdId;   // cookie was set earlier in this same request
            }
            if (ctx.Request.Cookies.TryGetValue(CookieName, out var raw) && Guid.TryParse(raw, out var id))
            {
                return id;
            }
            return null;
        }

        public Guid? GetOwnerId() => IsAuthenticated ? _currentUser.Id : GetGuestId();

        public Guid GetOrCreateOwnerId()
        {
            var existing = GetOwnerId();
            if (existing != null)
            {
                return existing.Value;
            }

            var ctx = _http.HttpContext ?? throw new InvalidOperationException("No HTTP context");
            var id = Guid.NewGuid();
            ctx.Response.Cookies.Append(CookieName, id.ToString(), new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = ctx.Request.IsHttps,
                Expires = DateTimeOffset.UtcNow.AddDays(30)
            });
            ctx.Items[CreatedKey] = id;
            return id;
        }

        public void ClearGuestId()
        {
            var ctx = _http.HttpContext;
            if (ctx == null) return;
            ctx.Response.Cookies.Delete(CookieName);
            ctx.Items.Remove(CreatedKey);
            ctx.Items[ClearedKey] = true;   // the request still carries the old cookie
        }
    }
}