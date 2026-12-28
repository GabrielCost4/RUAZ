using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Mapster;
using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Normalizer;

namespace RUAZ.Application.Services
{
    public class UserService(
        IUserRepository userRepository,
        IProductRepository productRepository
    )
    {
        public async Task<UserProfileResponse> GetProfileAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var userFound = await userRepository.GetById(id)
                ?? throw new NotFoundException("Usuário não encontrado!");

            return new UserProfileResponse(
                userFound.Name,
                userFound.Email,
                userFound.Bio
            );
        }

        public async Task<PagedResult<ProductResponse>> GetMyProductsAsync(
            Guid ownerId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var normalizedPage = page < 1 ? 1 : page;
            var normalizedPageSize = pageSize switch
            {
                < 1 => 8,
                > 100 => 100,
                _ => pageSize
            };

            var (items, totalCount) = await productRepository.GetPagedByOwnerIdAsync(
                ownerId,
                normalizedPage,
                normalizedPageSize,
                cancellationToken);

            return new PagedResult<ProductResponse>
            {
                Items = items.Adapt<List<ProductResponse>>(),
                Page = normalizedPage,
                PageSize = normalizedPageSize,
                TotalCount = totalCount
            };
        }

        public async Task<UpdateProfileResponse> UpdateProfileAsync(UpdateProfileRequest request, Guid id)
        {

            var userFound = await userRepository.GetById(id)
             ?? throw new NotFoundException("Usuário não encontrado!");

            if(!String.IsNullOrWhiteSpace(request.Name))
            {
                userFound.Name = request.Name.Trim();
                userFound.NameNormalized = StringNormalizer.Normalize(userFound.Name);

            }

            if(!String.IsNullOrWhiteSpace(request.Email))
            {
                userFound.Email = request.Email;
            }

            if(!String.IsNullOrWhiteSpace(request.Bio) && request.Bio.Length < 300)
            {
                userFound.Bio = request.Bio.Trim();
            }

            userFound.UpdatedAt = DateTime.UtcNow;

            await userRepository.UpdateAsync(userFound);

            return new UpdateProfileResponse(
              userFound.Name,
              userFound.Email,
              userFound.Bio
            );

        }
    }
}