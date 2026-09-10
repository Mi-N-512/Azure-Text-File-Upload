using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Azure.Storage.Files.Shares;
using Azure;

namespace FunctionToFile
{
    public static class DataFile
    {
        [FunctionName("DataFile")]
        public static async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)] HttpRequest req,
            ILogger log)
        {
            log.LogInformation("Function to store data in Azure file storage.");

            string fileContent = req.Query["content"];
            string fileName = req.Query["filename"];

            if (string.IsNullOrEmpty(fileContent) || string.IsNullOrEmpty(fileName))
            {
                return new BadRequestObjectResult("Pass parameters in query string");
            }

            string connectionString = Environment.GetEnvironmentVariable("AzureWebJobsStorage");
            //change fileshare
            string shareName = "Projectfileshare";
            try
            {
                ShareClient shareClient = new ShareClient(connectionString, shareName);
                ShareDirectoryClient directoryClient = shareClient.GetRootDirectoryClient();
                ShareFileClient fileClient = directoryClient.GetFileClient(fileName);
                byte[] fileBytes = System.Text.Encoding.UTF8.GetBytes(fileContent);
                using (MemoryStream stream = new MemoryStream(fileBytes))
                {
                    await fileClient.CreateAsync(stream.Length);
                    await fileClient.UploadRangeAsync(new HttpRange(0, stream.Length), stream);
                }
                return new OkObjectResult($"'{fileName}'upload successful.");
            }
            catch (Exception ex)
            {
                log.LogError($"An error occoured: {ex.Message}");
                return new StatusCodeResult(StatusCodes.Status500InternalServerError);
            }

            string name = req.Query["name"];

            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            dynamic data = JsonConvert.DeserializeObject(requestBody);
            name = name ?? data?.name;

            string responseMessage = string.IsNullOrEmpty(name)
                ? "This HTTP triggered function executed successfully. Pass a name in the query string or in the request body for a personalized response."
                : $"Hello, {name}. This HTTP triggered function executed successfully.";

            return new OkObjectResult(responseMessage);
        }
    }
}
//?content=This+is+a+test&filename=testfile.txt