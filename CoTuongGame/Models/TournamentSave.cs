namespace CoTuongGame.Models
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.Data.Entity.Spatial;

    public partial class TournamentSave
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public bool IsInProgress { get; set; }

        public int CurrentRound { get; set; }

        public bool IsChampion { get; set; }

        public string GeneratedBotNames { get; set; }

        public string Round2Winners { get; set; }

        public string Round3Winners { get; set; }

        [StringLength(100)]
        public string ChampionName { get; set; }

        public virtual User User { get; set; }
    }
}
