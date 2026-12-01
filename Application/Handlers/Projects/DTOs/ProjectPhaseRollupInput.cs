using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.DTOs;

public record ProjectPhaseRollupInput(ProjectPhaseStatus Status, ProjectPhaseFinance? Finance);
