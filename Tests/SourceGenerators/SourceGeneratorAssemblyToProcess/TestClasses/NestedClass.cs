using Realms;

namespace SourceGeneratorPlayground
{
    public partial class OuterClass
    {
        private partial class NestedClass : IRealmObject
        {
            public partial int Id { get; set; }

            public partial NestedClass? Link { get; set; }
        }
    }
}

