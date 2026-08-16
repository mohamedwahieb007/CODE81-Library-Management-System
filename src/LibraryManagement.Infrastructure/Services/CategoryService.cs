using LibraryManagement.Application.Common.Results;
using LibraryManagement.Application.DTOs.Categories;
using LibraryManagement.Application.Interfaces.Repositories;
using LibraryManagement.Application.Interfaces.Services;
using LibraryManagement.Domain.Entities;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categories;
    private readonly ApplicationDbContext _context;

    public CategoryService(ICategoryRepository categories, ApplicationDbContext context)
    {
        _categories = categories;
        _context = context;
    }

    public async Task<ServiceResult<IReadOnlyList<CategoryResponse>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _categories.GetAllAsync(cancellationToken);
        return ServiceResult<IReadOnlyList<CategoryResponse>>.Ok(categories.Select(Map).ToList());
    }

    public async Task<ServiceResult<IReadOnlyList<CategoryTreeResponse>>> GetTreeAsync(
        CancellationToken cancellationToken = default)
    {
        var categories = await _categories.GetAllAsync(cancellationToken);
        return ServiceResult<IReadOnlyList<CategoryTreeResponse>>.Ok(BuildTree(categories));
    }

    public async Task<ServiceResult<CategoryResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categories.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return ServiceResult<CategoryResponse>.NotFound("Category not found.");
        }

        return ServiceResult<CategoryResponse>.Ok(Map(category));
    }

    public async Task<ServiceResult<CategoryResponse>> CreateAsync(
        CategoryCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var parentId = request.ParentCategoryId;

        if (parentId.HasValue)
        {
            var parentExists = await _categories.ExistsAsync(parentId.Value, cancellationToken);
            if (!parentExists)
            {
                return ServiceResult<CategoryResponse>.NotFound("Parent category not found.");
            }
        }

        if (await _categories.NameExistsAsync(name, parentId, excludeId: null, cancellationToken))
        {
            return ServiceResult<CategoryResponse>.Conflict(
                "A category with this name already exists under the same parent.");
        }

        var category = new Category
        {
            Name = name,
            Description = TrimToNull(request.Description),
            ParentCategoryId = parentId
        };

        await _categories.AddAsync(category, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<CategoryResponse>.Created(Map(category));
    }

    public async Task<ServiceResult<CategoryResponse>> UpdateAsync(
        int id,
        CategoryUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await _categories.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return ServiceResult<CategoryResponse>.NotFound("Category not found.");
        }

        var name = request.Name.Trim();
        var parentId = request.ParentCategoryId;

        if (parentId.HasValue)
        {
            if (!await _categories.ExistsAsync(parentId.Value, cancellationToken))
            {
                return ServiceResult<CategoryResponse>.NotFound("Parent category not found.");
            }

            if (await _categories.WouldCreateCycleAsync(id, parentId.Value, cancellationToken))
            {
                return ServiceResult<CategoryResponse>.Conflict(
                    "Cannot assign this parent because it would create a category cycle.");
            }
        }

        if (await _categories.NameExistsAsync(name, parentId, excludeId: id, cancellationToken))
        {
            return ServiceResult<CategoryResponse>.Conflict(
                "A category with this name already exists under the same parent.");
        }

        category.Name = name;
        category.Description = TrimToNull(request.Description);
        category.ParentCategoryId = parentId;

        _categories.Update(category);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<CategoryResponse>.Ok(Map(category));
    }

    public async Task<ServiceResult<CategoryResponse>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categories.GetByIdWithChildrenAsync(id, cancellationToken);
        if (category is null)
        {
            return ServiceResult<CategoryResponse>.NotFound("Category not found.");
        }

        if (category.SubCategories.Count > 0)
        {
            return ServiceResult<CategoryResponse>.Conflict(
                "Cannot delete category because it still has child categories.");
        }

        var hasBooks = await _context.Books.AnyAsync(b => b.CategoryId == id, cancellationToken);
        if (hasBooks)
        {
            return ServiceResult<CategoryResponse>.Conflict(
                "Cannot delete category because one or more books still reference this category.");
        }

        _categories.Remove(category);
        await _context.SaveChangesAsync(cancellationToken);

        return ServiceResult<CategoryResponse>.Ok(Map(category), "Category deleted.");
    }

    internal static IReadOnlyList<CategoryTreeResponse> BuildTree(IReadOnlyList<Category> categories)
    {
        var nodes = categories.ToDictionary(
            c => c.Id,
            c => new CategoryTreeResponse
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                ParentCategoryId = c.ParentCategoryId
            });

        var roots = new List<CategoryTreeResponse>();

        foreach (var category in categories.OrderBy(c => c.Name))
        {
            var node = nodes[category.Id];
            if (category.ParentCategoryId is int parentId && nodes.TryGetValue(parentId, out var parent))
            {
                parent.Children.Add(node);
            }
            else
            {
                roots.Add(node);
            }
        }

        foreach (var node in nodes.Values)
        {
            node.Children = node.Children.OrderBy(c => c.Name).ToList();
        }

        return roots.OrderBy(r => r.Name).ToList();
    }

    private static CategoryResponse Map(Category category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        Description = category.Description,
        ParentCategoryId = category.ParentCategoryId,
        CreatedAt = category.CreatedAt,
        UpdatedAt = category.UpdatedAt
    };

    private static string? TrimToNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
