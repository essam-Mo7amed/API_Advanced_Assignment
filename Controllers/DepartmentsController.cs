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
public class DepartmentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public DepartmentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DepartmentDto>>> GetAll()
    {
        var departments = await _context.Departments
            .Select(d => new DepartmentDto
            {
                Id = d.Id,
                Name = d.Name,
                Description = d.Description,
                EmployeesCount = d.Employees.Count
            })
            .ToListAsync();

        return Ok(departments);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DepartmentDto>> GetById(int id)
    {
        var department = await _context.Departments
            .Where(d => d.Id == id)
            .Select(d => new DepartmentDto
            {
                Id = d.Id,
                Name = d.Name,
                Description = d.Description,
                EmployeesCount = d.Employees.Count
            })
            .FirstOrDefaultAsync();

        if (department is null)
        {
            return NotFound(new { message = "Department not found." });
        }

        return Ok(department);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<DepartmentDto>> Create([FromBody] DepartmentCreateUpdateDto dto)
    {
        var exists = await _context.Departments.AnyAsync(d => d.Name == dto.Name);
        if (exists)
        {
            return BadRequest(new { message = "Department name already exists." });
        }

        var department = new Department
        {
            Name = dto.Name,
            Description = dto.Description
        };

        _context.Departments.Add(department);
        await _context.SaveChangesAsync();

        var result = new DepartmentDto
        {
            Id = department.Id,
            Name = department.Name,
            Description = department.Description,
            EmployeesCount = 0
        };

        return CreatedAtAction(nameof(GetById), new { id = department.Id }, result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] DepartmentCreateUpdateDto dto)
    {
        var department = await _context.Departments.FindAsync(id);
        if (department is null)
        {
            return NotFound(new { message = "Department not found." });
        }

        var duplicate = await _context.Departments.AnyAsync(d => d.Name == dto.Name && d.Id != id);
        if (duplicate)
        {
            return BadRequest(new { message = "Department name already exists." });
        }

        department.Name = dto.Name;
        department.Description = dto.Description;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var department = await _context.Departments
            .Include(d => d.Employees)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (department is null)
        {
            return NotFound(new { message = "Department not found." });
        }

        if (department.Employees.Any())
        {
            return BadRequest(new { message = "Cannot delete department with assigned employees." });
        }

        _context.Departments.Remove(department);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}