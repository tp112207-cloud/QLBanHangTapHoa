using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using QLBanHang.Shared.DTO;

namespace QLBanHang.Web.Auth
{
    public class BlazorUserSession : IUserSession
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private int _maND;
        private string _tenDangNhap;
        private string _hoTen;
        private string _vaiTro;
        private bool _hydratedExplicitly;

        public BlazorUserSession(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private void EnsureHydratedFromHttpContext()
        {
            if (_hydratedExplicitly) return;
            ClaimsPrincipal user = _httpContextAccessor?.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated == true)
            {
                HydrateFromPrincipal(user);
            }
        }

        public void HydrateFromPrincipal(ClaimsPrincipal user)
        {
            if (user?.Identity?.IsAuthenticated != true)
            {
                Clear();
                return;
            }

            string idStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idStr, out int id) || id <= 0)
            {
                Clear();
                return;
            }

            _maND = id;
            _tenDangNhap = user.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
            _hoTen = user.FindFirstValue("HoTen") ?? _tenDangNhap;
            _vaiTro = user.FindFirstValue(ClaimTypes.Role) ?? "NhanVien";
            _hydratedExplicitly = true;
        }

        public int MaND
        {
            get { EnsureHydratedFromHttpContext(); return _maND; }
        }

        public string TenDangNhap
        {
            get { EnsureHydratedFromHttpContext(); return _tenDangNhap; }
        }

        public string HoTen
        {
            get { EnsureHydratedFromHttpContext(); return _hoTen; }
        }

        public string VaiTro
        {
            get { EnsureHydratedFromHttpContext(); return _vaiTro; }
        }

        public bool IsAuthenticated
        {
            get { EnsureHydratedFromHttpContext(); return _maND > 0 && !string.IsNullOrEmpty(_tenDangNhap); }
        }

        public bool IsChuCuaHang
        {
            get { return IsAuthenticated && string.Equals(VaiTro, "ChuCuaHang", StringComparison.OrdinalIgnoreCase); }
        }

        public string VaiTroHienThi
        {
            get
            {
                if (IsChuCuaHang) return "Chủ cửa hàng";
                if (IsAuthenticated) return "Nhân viên";
                return string.Empty;
            }
        }

        public void SetUser(int maND, string tenDangNhap, string hoTen, string vaiTro)
        {
            _maND = maND;
            _tenDangNhap = tenDangNhap;
            _hoTen = hoTen;
            _vaiTro = vaiTro;
            _hydratedExplicitly = true;
        }

        public void Clear()
        {
            _maND = 0;
            _tenDangNhap = null;
            _hoTen = null;
            _vaiTro = null;
            _hydratedExplicitly = false;
        }
    }
}
