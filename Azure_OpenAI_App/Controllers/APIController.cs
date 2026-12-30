using Azure.AI.Extensions.OpenAI;
using Azure.AI.OpenAI;
using Azure.AI.Projects;
using Azure.Identity;
using Azure.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using OpenAI.Chat;
using OpenAI.Responses;
using System.Net;
#pragma warning disable OPENAI001
#pragma warning disable AAIP002

namespace Azure_OpenAI_App.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class APIController : ControllerBase
    {
        private readonly string _deploymentName;
        private readonly IConfiguration _configuration;
        private static readonly ChatHistory _chatHistory = new ChatHistory(); 

        public APIController(IConfiguration config)
        {
            _deploymentName = "gpt-4.1-mini";
            _configuration = config;
            
        }

        //[HttpPost("ask")]
        //public async Task<IActionResult> Ask([FromBody] ChatRequest request)
        //{
        //    if (string.IsNullOrWhiteSpace(request.Prompt))
        //        return BadRequest("Prompt रिकामा असू शकत नाही.");

        //    //ChatClient chatClient = _azureClient.GetChatClient(_deploymentName);

        //    ChatCompletion completion = await chatClient.CompleteChatAsync(
        //    [
        //        new SystemChatMessage("You are a helpful AI assistant."),
        //        new UserChatMessage(request.Prompt)
        //    ]);

        //    var reply = completion.Content[0].Text;
        //    return Ok(new { response = reply });
        //}
        [HttpPost("agent")]
        public async Task<IActionResult> AskAgent([FromBody] ChatRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Prompt))
            {
                return BadRequest("Prompt रिकामा असू शकत नाही.");
            }

            const string endpoint = "https://linapatil7350-1879-resource.services.ai.azure.com/api/projects/linapatil7350-1879";
            const string agentName = "sleepy-agent-rr4g9cdzgv";

            AIProjectClient projectClient = new(new Uri(endpoint), new DefaultAzureCredential());
            AgentReference agentReference = new(name: agentName);
            ProjectResponsesClient responseClient = projectClient.ProjectOpenAIClient
                .GetProjectResponsesClientForAgent(agentReference);

            CreateResponseOptions responseOptions = new()
            {
                InputItems = { ResponseItem.CreateUserMessageItem(request.Prompt) }
            };

            ResponseResult response = await responseClient.CreateResponseAsync(responseOptions);
            var reply = response.GetOutputText();

            return Ok(new { response = reply });
        }
         [HttpPost("tool-agent")]
         public async Task<IActionResult> AskToolAgent([FromBody] ChatRequest request)
          {
            if (string.IsNullOrWhiteSpace(request.Prompt))
                return BadRequest("Prompt रिकामा असू शकत नाही.");

            // १. तुमची Azure OpenAI माहिती इथे टाका (तुम्ही आधी वापरलेलीच)
            string endpoint = _configuration["OpenAI:Endpoint"]!;
            //string apiKey = _configuration["OpenAI:ApiKey"]!;
            string deploymentName = _configuration["OpenAI:DeploymentName"]!;

            //// २. Semantic Kernel तयार करा
            //var builder = Kernel.CreateBuilder();
            //builder.AddAzureOpenAIChatCompletion(deploymentName, endpoint, apiKey);
            var builder = Kernel.CreateBuilder();
            var credentialoption = new DefaultAzureCredentialOptions
            {
                TenantId = "b1972f6b-66c8-4177-a5d6-6ff16975352f"
            };
            builder.AddAzureOpenAIChatCompletion(deploymentName: deploymentName, endpoint: endpoint,
                credentials: new DefaultAzureCredential(credentialoption));
            builder.Plugins.AddFromType<EmployeePlugin>();
            var kernel = builder.Build();

            // ४. AI ला स्वतःहून टूल निवडण्याची परवानगी द्या (Auto Tool Calling)
            var executionSettings = new OpenAIPromptExecutionSettings
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
            };

            // ५. AI ला प्रश्न विचारा
            var chatService = kernel.GetRequiredService<IChatCompletionService>();
            var result = await chatService.GetChatMessageContentAsync(
                request.Prompt,
                executionSettings: executionSettings,
                kernel: kernel
            );

            return Ok(new { response = result.Content });
        }

        [HttpPost("chat-memory")]
        public async Task<IActionResult> ChatWithMemory([FromBody] ChatRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Prompt))
                  return BadRequest("Prompt रिकामा असू शकत नाही.");

                ////string endpoint = _configuration["OpenAI:Endpoint"]!;
                ////string apiKey = _configuration["OpenAI:ApiKey"]!;
                ////string deploymentName = _configuration["OpenAI:DeploymentName"]!;

                //var builder = Kernel.CreateBuilder();
                //builder.AddAzureOpenAIChatCompletion(deploymentName, endpoint, apiKey);
                string endpoint = _configuration["OpenAI:Endpoint"]!;
                string deploymentName = _configuration["OpenAI:DeploymentName"]!;
            var builder = Kernel.CreateBuilder();
            var credentialoption = new DefaultAzureCredentialOptions
            {
                TenantId = "b1972f6b-66c8-4177-a5d6-6ff16975352f"
            };
            builder.AddAzureOpenAIChatCompletion(deploymentName: deploymentName, endpoint: endpoint, 
                credentials: new DefaultAzureCredential(credentialoption));
            builder.Plugins.AddFromType<EmployeePlugin>();
            var kernel = builder.Build();

            var executionSettings = new OpenAIPromptExecutionSettings
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
            };

            var chatService = kernel.GetRequiredService<IChatCompletionService>();

            // २. युजरचा नवीन प्रश्न हिस्ट्रीमध्ये जोडा
            _chatHistory.AddUserMessage(request.Prompt);

            // ३. फक्त एकच प्रश्न पाठवण्याऐवजी संपूर्ण _chatHistory AI ला पाठवा
            var result = await chatService.GetChatMessageContentAsync(
                _chatHistory,
                executionSettings: executionSettings,
                kernel: kernel
            );

            // ४. AI ने दिलेले उत्तरही हिस्ट्रीमध्ये सेव्ह करा (पुढच्या प्रश्नासाठी!)
            _chatHistory.AddAssistantMessage(result.Content ?? "");

            return Ok(new
            {
                response = result.Content,
                totalMessagesInMemory = _chatHistory.Count
            });
        }
    }

    public record ChatRequest(string Prompt);
}

