using Application.Common.Constants;
using Domain.Entities.Business;
using Domain.Exceptions;

namespace Application.Common.Helpers;

public static class ProjectRevisionGuard
{
    public static void Check(Project project, long expected)
    {
        if (expected < 0 || project.Revision != expected)
            throw new ProjectDossierException(409, MessageConstants.ProjectDossier.RevisionMismatch);
    }
}
