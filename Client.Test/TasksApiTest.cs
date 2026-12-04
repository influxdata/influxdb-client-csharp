using System.Linq;
using System.Threading.Tasks;
using InfluxDB.Client.Core.Test;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using WireMock.RequestBuilders;

namespace InfluxDB.Client.Test
{
    [TestFixture]
    public class TasksApiTest : AbstractMockServerTest
    {
        private InfluxDBClient _client;
        private TasksApi _tasksApi;

        [SetUp]
        public new void SetUp()
        {
            _client = new InfluxDBClient(MockServerUrl, "token");
            _tasksApi = _client.GetTasksApi();

            MockServer
                .Given(Request.Create().WithPath("/api/v2/tasks").UsingPost())
                .RespondWith(CreateResponse("{\"id\":\"0a\",\"orgID\":\"0b\",\"name\":\"n\",\"flux\":\"\"}",
                    "application/json"));
        }

        [TearDown]
        public void TearDown()
        {
            _client?.Dispose();
        }

        [Test]
        public async Task CreateTaskEveryEscapesName()
        {
            await _tasksApi.CreateTaskEveryAsync("my \"task\" \\ ${x}", "from(bucket: \"b\")", "1h", "0b");

            var flux = RequestFlux();
            StringAssert.EndsWith("option task = {name: \"my \\\"task\\\" \\\\ \\${x}\", every: 1h}", flux);
        }

        [Test]
        public async Task CreateTaskCronEscapesNameAndCron()
        {
            await _tasksApi.CreateTaskCronAsync("a\"b", "from(bucket: \"b\")", "0 * * * *\"", "0b");

            var flux = RequestFlux();
            StringAssert.EndsWith("option task = {name: \"a\\\"b\", cron: \"0 * * * *\\\"\"}", flux);
        }

        private string RequestFlux()
        {
            var body = MockServer.LogEntries.Last().RequestMessage.Body;
            return JObject.Parse(body)["flux"]!.ToString();
        }
    }
}

