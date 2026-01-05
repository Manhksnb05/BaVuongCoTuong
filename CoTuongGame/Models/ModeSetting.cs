namespace CoTuongGame.Models
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.Data.Entity.Spatial;

    public partial class ModeSetting
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        [Required]
        [StringLength(50)]
        public string ModeName { get; set; }

        public int? Difficulty { get; set; }

        public int? TimeIndex { get; set; }

        public int? SideIndex { get; set; }

        public bool? IsMute { get; set; }

        public virtual User User { get; set; }
    }
}
