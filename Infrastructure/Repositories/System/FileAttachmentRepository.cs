using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class FileAttachmentRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<FileAttachment>(dbContextResolver), IFileAttachmentRepository
{
}