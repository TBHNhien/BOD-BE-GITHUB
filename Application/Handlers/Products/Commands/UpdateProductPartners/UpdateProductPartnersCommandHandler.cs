using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.UpdateProductPartners;

public class UpdateProductPartnersCommandHandler(IProductRepository productRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateProductPartnersCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateProductPartnersCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var product = await productRepository.GetForUpdateAsync(request.Id, false, ct);
            if (product == null)
                return AppResponse.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

            if (!await productRepository.SyncPartnerLinksAsync(product, request.Items!, ct))
                return AppResponse.Fail(MessageConstants.Partner.NotFound);

            productRepository.MarkUpdated(product);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
