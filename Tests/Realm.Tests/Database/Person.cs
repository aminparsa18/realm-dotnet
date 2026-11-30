////////////////////////////////////////////////////////////////////////////
//
// Copyright 2016 Realm Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//
////////////////////////////////////////////////////////////////////////////

using System;
using System.Collections.Generic;
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database
{
    public partial class Person : TestRealmObject
    {
        // Automatically implemented (overridden) properties
        public partial string? FirstName { get; set; }

        public partial string? LastName { get; set; }

        public partial float Score { get; set; }

        public partial double Latitude { get; set; }

        public partial double Longitude { get; set; }

        public partial long Salary { get; set; }

        public partial bool? IsAmbivalent { get; set; }

        public partial DateTimeOffset Birthday { get; set; }

        public partial byte[]? PublicCertificateBytes { get; set; }

        public partial string? OptionalAddress { get; set; }

        // Property that's not persisted in Realm
        [Ignored]
        public bool IsOnline { get; set; }

        // Composite property
        [Ignored]
        public string FullName
        {
            get
            {
                return FirstName + " " + LastName;
            }

            set
            {
                var parts = value.Split(' ');
                FirstName = parts[0];
                LastName = parts[^1];
            }
        }

        // Re-mapped property
        [MapTo("Email")]
        private partial string? Email_ { get; set; }

        // Wrapped version of previous property
        [Ignored]
        public string? Email
        {
            get
            {
                return Email_;
            }

            set
            {
                if (value?.Contains("@") != true)
                {
                    throw new Exception("Invalid email address");
                }

                Email_ = value;
            }
        }

        public partial bool IsInteresting { get; set; }

        private string? _nickname;

        public string? Nickname
        {
            get
            {
                return _nickname;
            }

            set
            {
                _nickname = value;
            }
        }

        public partial IList<Person> Friends { get; }

        public override string? ToString() => $"{FirstName} {LastName}";
    }
}
