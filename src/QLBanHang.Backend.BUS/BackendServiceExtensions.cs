using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QLBanHang.Backend.BUS.Security;
using QLBanHang.Backend.BUS.Services;
using QLBanHang.Backend.DAL;

namespace QLBanHang.Backend.BUS
{
    public static class BackendServiceExtensions
    {
        public static IServiceCollection AddQLBanHangBackend(this IServiceCollection services, IConfiguration configuration)
        {
            DbHelper.Configure(configuration);

            services.AddScoped<AuthGuard>();
            services.AddScoped<NguoiDungBUS>();
            services.AddScoped<HangHoaBUS>();
            services.AddScoped<DanhMucBUS>();
            services.AddScoped<KhachHangBUS>();
            services.AddScoped<NhaCungCapBUS>();
            services.AddScoped<BanHangBUS>();
            services.AddScoped<NhapHangBUS>();
            services.AddScoped<CongNoBUS>();
            services.AddScoped<ThongKeBUS>();
            services.AddScoped<HeThongBUS>();
            services.AddScoped<UnitConversionBUS>();
            services.AddScoped<ChatAssistantBUS>();

            return services;
        }
    }
}
