using Realms;

namespace QuickJournal.Models
{
    public partial class JournalEntry : IRealmObject
    {
        public partial string? Title { get; set; }

        public partial string? Body { get; set; }

        public partial EntryMetadata? Metadata { get; set; }
    }
}
