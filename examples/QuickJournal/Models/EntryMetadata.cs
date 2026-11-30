using Realms;

namespace QuickJournal.Models
{
    public partial class EntryMetadata : IEmbeddedObject
    {
        public partial DateTimeOffset CreatedDate { get; set; }

        public partial DateTimeOffset LastModifiedDate { get; set; }
    }
}