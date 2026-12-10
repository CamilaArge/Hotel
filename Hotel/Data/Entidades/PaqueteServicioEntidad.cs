using System.ComponentModel.DataAnnotations.Schema;

namespace Hotel.Data.Entidades
{
    [Table("PaqueteServicio")]
    public class PaqueteServicioEntidad
    {
        public int IdPaquete { get; set; }

        public int IdServicio { get; set; }
    }
}
