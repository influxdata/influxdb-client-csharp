using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using InfluxDB.Client.Api.Domain;
using InfluxDB.Client.Core.Test;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Tomlyn;
using Tomlyn.Model;
using WireMock.RequestBuilders;

namespace InfluxDB.Client.Test
{
    [TestFixture]
    public class TelegrafsApiTest : AbstractMockServerTest
    {
        private InfluxDBClient _client;
        private ITelegrafsApi _telegrafsApi;

        [SetUp]
        public new void SetUp()
        {
            _client = new InfluxDBClient(MockServerUrl, "token");
            _telegrafsApi = _client.GetTelegrafsApi();

            MockServer
                .Given(Request.Create().WithPath("/api/v2/telegrafs").UsingPost())
                .RespondWith(CreateResponse("{\"id\":\"0a\",\"orgID\":\"0b\",\"name\":\"n\",\"config\":\"\"}",
                    "application/json"));
        }

        [TearDown]
        public void TearDown()
        {
            _client?.Dispose();
        }

        [Test]
        public async Task CreateTelegrafEscapesStringValues()
        {
            var agentConfiguration = new Dictionary<string, object>
            {
                { "logfile", "C:\\logs\\telegraf.log" },
                { "hostname", "my \"host\"" }
            };
            var pluginConfig = new Dictionary<string, object>
            {
                { "files", new List<string> { "C:\\data\\a.log", "say \"hi\"" } }
            };
            var plugins = new List<TelegrafPlugin>
            {
                new TelegrafPlugin(TelegrafPlugin.TypeEnum.Input, "tail", config: pluginConfig)
            };

            await _telegrafsApi.CreateTelegrafAsync("n", "d", "0b", agentConfiguration, plugins);

            var toml = TomlSerializer.Deserialize<TomlTable>(RequestConfig());
            var agent = (TomlTable)toml["agent"];
            Assert.AreEqual("C:\\logs\\telegraf.log", agent["logfile"]);
            Assert.AreEqual("my \"host\"", agent["hostname"]);

            var tail = (TomlTableArray)((TomlTable)toml["input"])["tail"];
            var files = (TomlArray)tail[0]["files"];
            Assert.AreEqual("C:\\data\\a.log", files[0]);
            Assert.AreEqual("say \"hi\"", files[1]);
        }

        private string RequestConfig()
        {
            var body = MockServer.LogEntries.Last().RequestMessage.Body;
            return JObject.Parse(body)["config"]!.ToString();
        }
    }
}