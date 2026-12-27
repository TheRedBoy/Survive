using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Survive.Persistence
{
    internal static class ProgressJson
    {
        private static readonly JsonLoadSettings LoadSettings =
            new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error };

        public static string Write(ProgressSnapshot snapshot)
        {
            var record = new JObject
            {
                ["_version"] = snapshot.Version,
                ["_walletBalance"] = snapshot.WalletBalance,
                ["_currentWave"] = snapshot.CurrentWave,
                ["_shelterId"] = snapshot.ShelterId,
                ["_slots"] = new JArray(snapshot.Slots.Select(slot => new JObject
                {
                    ["_id"] = slot.Id,
                    ["_cleared"] = slot.Cleared,
                    ["_blueprint"] = slot.Blueprint,
                    ["_specialist"] = slot.Specialist,
                    ["_defender"] = slot.Defender
                })),
                ["_heroIds"] = new JArray(snapshot.HeroIds),
                ["_blueprintIds"] = new JArray(snapshot.BlueprintIds),
                ["_upgradeIds"] = new JArray(snapshot.UpgradeIds),
                ["_unknownRoomIds"] = new JArray(snapshot.UnknownRoomIds)
            };
            return record.ToString(Formatting.None);
        }

        public static ProgressLoadStatus Read(string json, out ProgressSnapshot snapshot, out int version)
        {
            snapshot = null;
            using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
            JObject record = JObject.Load(reader, LoadSettings);
            version = Integer(record["_version"]);
            if (reader.Read() || version < 1)
                return ProgressLoadStatus.Corrupt;
            if (version > ProgressSnapshot.CurrentVersion)
                return ProgressLoadStatus.UnsupportedVersion;

            int balance = Integer(record["_walletBalance"]);
            int wave = Integer(record["_currentWave"]);
            snapshot = version == 1
                ? Migrate(record, balance, wave)
                : new ProgressSnapshot(balance, wave, Id(record["_shelterId"]), ArrayField(record["_slots"]).Select(Slot),
                    Ids(record["_heroIds"]), Ids(record["_blueprintIds"]), Ids(record["_upgradeIds"]),
                    Ids(record["_unknownRoomIds"]));
            return ProgressLoadStatus.Loaded;
        }

        private static ProgressSnapshot Migrate(JObject record, int balance, int wave)
        {
            string[] rooms = Ids(record["_clearedRoomIds"]);
            bool wire = OptionalFlag(record["_hasBarbedWire"]);
            bool hired = OptionalFlag(record["_hasHiredFloor2Defender"]) && rooms.Contains("floor-2");
            bool assigned = OptionalFlag(record["_isFloor2DefenderAssigned"]) && hired;
            return new ProgressSnapshot(balance, wave, rooms, wire, hired, assigned);
        }

        private static SlotSnapshot Slot(JToken token)
        {
            if (!(token is JObject slot) || slot["_cleared"]?.Type != JTokenType.Boolean)
                throw new JsonException("Invalid slot.");
            return new SlotSnapshot(Id(slot["_id"]), slot["_cleared"].Value<bool>(),
                NullableId(slot["_blueprint"]), NullableId(slot["_specialist"]), NullableId(slot["_defender"]));
        }

        private static int Integer(JToken token)
        {
            if (token?.Type == JTokenType.Integer && int.TryParse(token.ToString(Formatting.None), out int value))
                return value;
            throw new JsonException("Expected 32-bit integer.");
        }

        private static bool OptionalFlag(JToken token)
        {
            if (token == null)
                return false;
            if (token.Type != JTokenType.Boolean)
                throw new JsonException("Invalid legacy flag.");
            return token.Value<bool>();
        }

        private static JArray ArrayField(JToken token) => token as JArray ?? throw new JsonException("Expected array.");
        private static string[] Ids(JToken token) => ArrayField(token).Select(Id).ToArray();
        private static string NullableId(JToken token) => token?.Type == JTokenType.Null ? null : Id(token);
        private static string Id(JToken token) => token?.Type == JTokenType.String
            ? token.Value<string>() : throw new JsonException("Expected ID.");
    }
}
