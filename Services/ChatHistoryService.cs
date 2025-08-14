using Microsoft.SemanticKernel.ChatCompletion;

namespace ChatBotProject.Services;

public class ChatHistoryService
{
    public ChatHistory ChatHistory { get; } = new ChatHistory();
}