using System;
using QLBanHang.Shared.DTO;

namespace QLBanHang.Backend.BUS.Security
{
    public class AuthGuard
    {
        private readonly IUserSession _session;

        public AuthGuard(IUserSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        public IUserSession Session
        {
            get { return _session; }
        }

        public void RequireAuthenticated()
        {
            if (!_session.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Phiên đăng nhập không hợp lệ hoặc đã hết hạn. Vui lòng đăng nhập lại.");
            }
        }

        public void RequireChuCuaHang()
        {
            RequireAuthenticated();
            if (!_session.IsChuCuaHang)
            {
                throw new UnauthorizedAccessException("Chức năng này chỉ dành cho Chủ cửa hàng. Bạn không có quyền thực hiện.");
            }
        }
    }
}
