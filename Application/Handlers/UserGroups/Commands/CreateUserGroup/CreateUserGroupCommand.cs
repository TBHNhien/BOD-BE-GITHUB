using System.ComponentModel.DataAnnotations;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Mapster;
using MediatR;

namespace Application.Handlers.UserGroups.Commands.CreateUserGroup;

public class CreateUserGroupCommand : IRequest<AppResponse>
{
    [Required]
    [MaxLength(AppConstants.MaxCommonLength)]
    public required string Name { get; set; }

    [MaxLength(AppConstants.MaxUncommonLength)]
    public string? Description { get; set; }
}

