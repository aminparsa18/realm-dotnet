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

#ifndef NOTIFICATIONS_CS_HPP
#define NOTIFICATIONS_CS_HPP

#include "marshalling.hpp"
#include <memory>
#include <realm/object-store/collection_notifications.hpp>
#include <realm/object-store/dictionary.hpp>
#include <realm/object-store/list.hpp>
#include <realm/object-store/results.hpp>
#include <realm/object-store/set.hpp>
#include "error_handling.hpp"

using namespace realm::binding;

namespace realm {
struct MarshallableCollectionChangeSet {
    MarshaledVector<size_t> deletions;
    MarshaledVector<size_t> insertions;
    MarshaledVector<size_t> modifications;
    MarshaledVector<size_t> modifications_new;

    MarshaledVector<CollectionChangeSet::Move> moves;

    bool cleared;

    MarshaledVector<int32_t> properties;
};

struct MarshallableDictionaryChangeSet {
    MarshaledVector<realm_value_t> deletions;
    MarshaledVector<realm_value_t> insertions;
    MarshaledVector<realm_value_t> modifications;
};

struct ManagedNotificationTokenContext {
    // Keeps alive the private collection a shallow subscription is registered on (see make_unshared_for_shallow).
    // Declared first so it is destroyed last: the token must be released before the collection that owns its notifier.
    std::shared_ptr<void> owner;
    // Declared before token so it is destroyed after it: members are destroyed in reverse order,
    // and the token's callback reads the schema.
    std::unique_ptr<ObjectSchema> schema;
    NotificationToken token;
    void* managed_object = nullptr;
};

using ObjectNotificationCallbackT = void(void* managed_results, MarshallableCollectionChangeSet*, key_path_collection_type type, void* callback);
using DictionaryNotificationCallbackT = void(void* managed_results, MarshallableDictionaryChangeSet*);

extern std::function<ObjectNotificationCallbackT> s_object_notification_callback;
extern std::function<DictionaryNotificationCallbackT> s_dictionary_notification_callback;

inline int32_t get_property_index(const ObjectSchema* schema, const ColKey column_key) {
    if (!schema)
        return 0;

    auto const& props = schema->persisted_properties;
    for (size_t i = 0; i < props.size(); ++i) {
        if (props[i].column_key == column_key) {
            return int32_t(i);
        }
    }

    return -1;
}

inline std::vector<size_t> get_indexes_vector(const IndexSet& indexSet)
{
    if (indexSet.count() < (size_t)-1) {
        return std::vector<size_t>(indexSet.as_indexes().begin(), indexSet.as_indexes().end());
    }

    return std::vector<size_t>();
}

static inline std::vector<realm_value_t> get_keys_vector(const std::vector<Mixed>& keySet)
{
    std::vector<realm_value_t> result;
    result.reserve(keySet.size());

    for (auto& key : keySet) {
        result.push_back(to_capi(key));
    }

    return result;
}

static inline void handle_changes(ManagedNotificationTokenContext* context, CollectionChangeSet changes, key_path_collection_type type,
    void* callback) {
    if (changes.empty()) {
        s_object_notification_callback(context->managed_object, nullptr, type, callback);
    }
    else {
        auto deletions = get_indexes_vector(changes.deletions);
        auto insertions = get_indexes_vector(changes.insertions);
        auto modifications = get_indexes_vector(changes.modifications);
        auto modifications_new = get_indexes_vector(changes.modifications_new);

        std::vector<int32_t> properties;

        for (auto& pair : changes.columns) {
                if (!pair.second.empty()) {
                    properties.emplace_back(get_property_index(context->schema.get(), ColKey(pair.first)));
                }
        }

        MarshallableCollectionChangeSet marshallable_changes{
            deletions,
            insertions,
            modifications,
            modifications_new,
            changes.moves,
            changes.collection_was_cleared,
            properties
        };

        s_object_notification_callback(context->managed_object, &marshallable_changes, type, callback);
    }
}

// Core keeps one notifier per collection instance, shared by all its callbacks, and it reports object modifications
// to every callback as soon as one of them is unfiltered (realm-dotnet#3613). Copying a collection copies the
// notifier pointer, so a shallow subscription is registered on a freshly constructed collection instead, which
// gets a notifier of its own with a shallow-only modification checker.
inline std::shared_ptr<List> make_unshared_for_shallow(const List* list)
{
    return std::make_shared<List>(list->get_realm(), list->get_impl());
}

inline std::shared_ptr<object_store::Set> make_unshared_for_shallow(const object_store::Set* set)
{
    return std::make_shared<object_store::Set>(set->get_realm(), set->get_impl());
}

inline std::shared_ptr<object_store::Dictionary> make_unshared_for_shallow(const object_store::Dictionary* dictionary)
{
    return std::make_shared<object_store::Dictionary>(dictionary->get_realm(), dictionary->get_impl());
}

inline std::shared_ptr<Results> make_unshared_for_shallow(const Results* results)
{
    if (auto collection = results->get_collection()) {
        return std::make_shared<Results>(results->get_realm(), collection, results->get_descriptor_ordering());
    }

    return std::make_shared<Results>(results->get_realm(), results->get_query(), results->get_descriptor_ordering());
}

template<typename Subscriber>
inline ManagedNotificationTokenContext* subscribe_for_notifications(void* managed_object, Subscriber subscriber,
    key_path_collection_type type, void* callback = nullptr, ObjectSchema* schema = nullptr,
    std::shared_ptr<void> owner = nullptr)
{
    // Owned here until returned, so the context and its schema are freed if subscribing throws.
    auto context = std::make_unique<ManagedNotificationTokenContext>();
    context->owner = std::move(owner);
    context->managed_object = managed_object;
    context->schema.reset(schema);
    context->token = subscriber([context = context.get(), type, callback](CollectionChangeSet changes) {
        handle_changes(context, changes, type, callback);
    });

    return context.release();
}

static inline std::optional<KeyPathArray> build_keypath_array_impl(const SharedRealm& realm, StringData class_name, key_path_collection_type type, realm_string_t* keypaths, size_t len) {
    std::optional<KeyPathArray> keypath_array;

    switch (type) {
    case key_path_collection_type::FULL: {
        std::vector<std::string> keypaths_vector;
        for (size_t i = 0; i < len; i++) {
            keypaths_vector.push_back(capi_to_std(keypaths[i]));
        }
        keypath_array = realm->create_key_path_array(class_name, keypaths_vector);
        break;
    }
    case key_path_collection_type::SHALLOW:
        keypath_array = std::make_optional(KeyPathArray());
        break;
    case key_path_collection_type::DEFAULT:
        keypath_array = std::nullopt;
        break;
    default:
        REALM_UNREACHABLE();
        break;
    }

    return keypath_array;
}

static inline std::optional<KeyPathArray> build_keypath_array(Results* results, key_path_collection_type type,
    realm_string_t* keypaths, size_t keypaths_len) {
    const auto& class_name = type == key_path_collection_type::FULL ? results->get_table()->get_class_name() : "";
    return build_keypath_array_impl(results->get_realm(), class_name, type, keypaths, keypaths_len);
}

static inline std::optional<KeyPathArray> build_keypath_array(object_store::Collection* collection, key_path_collection_type type, 
    realm_string_t* keypaths, size_t keypaths_len) {
    const auto& class_name = type == key_path_collection_type::FULL ? collection->get_object_schema().name : "";
    return build_keypath_array_impl(collection->get_realm(), class_name, type, keypaths, keypaths_len);
}

}

#endif // NOTIFICATIONS_CS_HPP
