namespace QLBanHang.Shared.DTO.Entities
{
    public class CauHinhHeThong
    {
        public string KhoaCauHinh { get; set; }
        public string GiaTri { get; set; }
        public string MoTa { get; set; }

        public CauHinhHeThong()
        {
            KhoaCauHinh = string.Empty;
            GiaTri = string.Empty;
        }
    }
}
