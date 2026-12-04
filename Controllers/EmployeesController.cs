using API_Advanced_Assignment.Data;
using API_Advanced_Assignment.DTOs;
using API_Advanced_Assignment.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Runtime.InteropServices;

namespace API_Advanced_Assignment.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public EmployeesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EmployeeDto>>> GetAll([FromQuery] int? departmentId)
    {
        var query = _context.Employees
            .Include(e => e.Department)
            .AsQueryable();

        if (departmentId.HasValue)
        {
            query = query.Where(e => e.DepartmentId == departmentId.Value);
        }

        var employees = await query
            .Select(e => new EmployeeDto
            {
                Id = e.Id,
                FullName = e.FullName,
                Email = e.Email,
                Position = e.Position,
                Salary = e.Salary,
                HireDate = e.HireDate,
                DepartmentId = e.DepartmentId,
                DepartmentName = e.Department != null ? e.Department.Name : string.Empty
            })
            .ToListAsync();

        return Ok(employees);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EmployeeDto>> GetById(int id)
    {
        var employee = await _context.Employees
            .Include(e => e.Department)
            .Where(e => e.Id == id)
            .Select(e => new EmployeeDto
            {
                Id = e.Id,
                FullName = e.FullName,
                Email = e.Email,
                Position = e.Position,
                Salary = e.Salary,
                HireDate = e.HireDate,
                DepartmentId = e.DepartmentId,
                DepartmentName = e.Department != null ? e.Department.Name : string.Empty
            })
            .FirstOrDefaultAsync();

        if (employee is null)
        {
            return NotFound(new { message = "Employee not found." });
        }

        return Ok(employee);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<EmployeeDto>> Create([FromBody] EmployeeCreateUpdateDto dto)
    {
        var department = await _context.Departments.FindAsync(dto.DepartmentId);
        if (department is null)
        {
            return BadRequest(new { message = "Invalid DepartmentId." });
        }

        var emailExists = await _context.Employees.AnyAsync(e => e.Email == dto.Email);
        if (emailExists)
        {
            return BadRequest(new { message = "Employee email already exists." });
        }

        var employee = new Employee
        {
            FullName = dto.FullName,
            Email = dto.Email,
            Position = dto.Position,
            Salary = dto.Salary,
            HireDate = dto.HireDate,
            DepartmentId = dto.DepartmentId
        };

        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        var result = new EmployeeDto
        {
            Id = employee.Id,
            FullName = employee.FullName,
            Email = employee.Email,
            Position = employee.Position,
            Salary = employee.Salary,
            HireDate = employee.HireDate,
            DepartmentId = employee.DepartmentId,
            DepartmentName = department.Name
        };

        return CreatedAtAction(nameof(GetById), new { id = employee.Id }, result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Update(int id, [FromBody] EmployeeCreateUpdateDto dto)
    {
        var employee = await _context.Employees.FindAsync(id);
        if (employee is null)
        {
            return NotFound(new { message = "Employee not found." });
        }

        var departmentExists = await _context.Departments.AnyAsync(d => d.Id == dto.DepartmentId);
        if (!departmentExists)
        {
            return BadRequest(new { message = "Invalid DepartmentId." });
        }

        var duplicateEmail = await _context.Employees.AnyAsync(e => e.Email == dto.Email && e.Id != id);
        if (duplicateEmail)
        {
            return BadRequest(new { message = "Employee email already exists." });
        }

        employee.FullName = dto.FullName;
        employee.Email = dto.Email;
        employee.Position = dto.Position;
        employee.Salary = dto.Salary;
        employee.HireDate = dto.HireDate;
        employee.DepartmentId = dto.DepartmentId;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var employee = await _context.Employees.FindAsync(id);
        if (employee is null)
        {
            return NotFound(new { message = "Employee not found." });
        }

        _context.Employees.Remove(employee);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}