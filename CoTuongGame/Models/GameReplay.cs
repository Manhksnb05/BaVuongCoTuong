namespace CoTuongGame.Models
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.Data.Entity.Spatial;

    public partial class GameReplay
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public DateTime? DatePlayed { get; set; }

        [StringLength(50)]
        public string GameMode { get; set; }

        [StringLength(20)]
        public string Result { get; set; }

        [StringLength(100)]
        public string OpponentName { get; set; }

        public int? TotalMoves { get; set; }

        public string MoveListJson { get; set; }

        public virtual User User { get; set; }
    }
}
