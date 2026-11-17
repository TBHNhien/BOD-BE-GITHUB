using System.ComponentModel.DataAnnotations;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.UserGroups.Commands.DeleteUserGroup;

public class DeleteUserGroupCommand : IRequest<AppResponse>
{
    [Required]
    public required ulong Id { get; set; }
}

