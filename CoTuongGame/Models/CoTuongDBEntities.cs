using System;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity;
using System.Linq;

namespace CoTuongGame.Models
{
    public partial class CoTuongDBEntities : DbContext
    {
        public CoTuongDBEntities()
            : base("name=CoTuongDBEntities")
        {
        }

        public virtual DbSet<GameReplay> GameReplays { get; set; }
        public virtual DbSet<ModeSetting> ModeSettings { get; set; }
        public virtual DbSet<TournamentSave> TournamentSaves { get; set; }
        public virtual DbSet<User> Users { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
        }
    }
}
