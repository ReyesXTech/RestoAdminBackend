using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;

namespace RestoAdmin.Application.Features.User;

public record GetUserByIdQuery(Guid Id) : IRequest<UserResponse>;

public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserResponse>
{
    private readonly IUserRepository _userRepository;

    public GetUserByIdQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserResponse> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.Id, cancellationToken);
        if (user is null)
            throw new NotFoundException(nameof(User), request.Id);

        return new UserResponse(
            user.Id,
            user.FullName,
            user.Email,
            user.Phone?.ToDisplayString(),
            user.Role.ToString(),
            user.CreatedAtUtc,
            user.LastLoginUtc,
            user.IsActive
        );
    }
}