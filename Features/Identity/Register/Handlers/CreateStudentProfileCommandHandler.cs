using MediatR;
using exam_system.Domain.Entities.Identity;
using exam_system.Features.Identity.Register.Commands;
using exam_system.Features.Shared;
using exam_system.Persistence.DataAccess;

namespace exam_system.Features.Identity.Register.Handlers;

// Inserts one Student row so Enrollments and QuizAttempts (which FK to Students.Id) work for every registered student.
public class CreateStudentProfileCommandHandler
    : IRequestHandler<CreateStudentProfileCommand, RequestResponse<Guid>>
{
    private readonly IGenericRepository<Student> _students;
    private readonly IUnitOfWork _unitOfWork;

    public CreateStudentProfileCommandHandler(
        IGenericRepository<Student> students,
        IUnitOfWork unitOfWork)
    {
        _students = students;
        _unitOfWork = unitOfWork;
    }

    public async Task<RequestResponse<Guid>> Handle(CreateStudentProfileCommand request, CancellationToken cancellationToken)
    {
        var student = new Student
        {
            UserId = request.UserId,
            StudentCode = $"STU-{DateTime.UtcNow:yyyy}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"
        };

        await _students.AddAsync(student);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return RequestResponse<Guid>.Ok(student.Id);
    }
}
