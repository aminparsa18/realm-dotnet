using System;
using Realms;
using MongoDB.Bson;

namespace SourceGeneratorAssemblyToProcess
{
    public partial class InitializerNamespaceClass : IRealmObject
    {
        public partial string Id { get; set; }

        public InitializerNamespaceClass()
        {
            Id = ObjectId.GenerateNewId().ToString();
        }
    }
}

