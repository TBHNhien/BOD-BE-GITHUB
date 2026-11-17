using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Users.Commands.DeleteUsers;

public class DeleteUsersCommand : IRequest<AppResponse>
{
    [Required]
    public ulong DeleteId { get; set; }
}