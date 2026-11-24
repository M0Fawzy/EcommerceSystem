using System;
using System.Collections.Generic;
using System.Text;



namespace Acme.MyProject
{
    public interface ICartOwner
    {
        bool IsAuthenticated { get; }
        Guid? GetGuestId();            // cookie value, null if none
        Guid? GetOwnerId();            // user id if logged in, else guest id, else null
        Guid GetOrCreateOwnerId();     // same, but creates the guest cookie if needed
        void ClearGuestId();
    }
}
