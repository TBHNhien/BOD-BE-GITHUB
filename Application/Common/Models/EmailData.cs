namespace Application.Common.Models;

public class EmailData
{
    public string? FromEmail { get; set; }
    public required List<string> ToEmails { get; set; } = [];
    public List<string> CcEmails { get; set; } = [];
    public required string Subject { get; set; } = string.Empty;
    public string? BodyHtml { get; set; }
    public string? Template { get; set; }
    public Dictionary<string, string> Data { get; set; } = [];
    public List<EmailAttachment> Attachments { get; set; } = [];
}

public class EmailAttachment
{
    public required string FileName { get; set; }
    public required string ContentType { get; set; }
    public required byte[] Content { get; set; }
}