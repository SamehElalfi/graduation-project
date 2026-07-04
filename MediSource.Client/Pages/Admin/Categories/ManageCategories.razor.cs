using Microsoft.AspNetCore.Components;
using MediSource.Client.Repositories;
using MediSource.Client.Repositories.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace MediSource.Client.Pages.Admin.Categories;

public partial class ManageCategories
{
    [Inject] 
    public ICategoryRepository CategoryRepository { get; set; } = default!;

    private IEnumerable<CategoryResponse>? categories;
    private string newCategoryName = "";
    private string? errorMessage;
    private bool isSubmitting;
    private Guid? editingCategoryId;

    protected override async Task OnInitializedAsync()
    {
        await LoadCategories();
    }

    private async Task LoadCategories()
    {
        categories = await CategoryRepository.GetCategoriesAsync();
    }

    private async Task HandleSubmit()
    {
        if (string.IsNullOrWhiteSpace(newCategoryName)) return;

        isSubmitting = true;
        errorMessage = null;

        try
        {
            bool success;
            if (editingCategoryId == null)
            {
                success = await CategoryRepository.CreateCategoryAsync(newCategoryName);
            }
            else
            {
                success = await CategoryRepository.UpdateCategoryAsync(editingCategoryId.Value, newCategoryName);
            }

            if (success)
            {
                newCategoryName = "";
                editingCategoryId = null;
                await LoadCategories();
            }
            else
            {
                errorMessage = "Failed to save category. It might already exist.";
            }
        }
        catch
        {
            errorMessage = "An error occurred. Please try again.";
        }
        finally
        {
            isSubmitting = false;
        }
    }

    private void StartEdit(CategoryResponse category)
    {
        editingCategoryId = category.Id;
        newCategoryName = category.Name;
        errorMessage = null;
    }

    private void CancelEdit()
    {
        editingCategoryId = null;
        newCategoryName = "";
        errorMessage = null;
    }

    private async Task DeleteCategory(Guid id)
    {
        if (await CategoryRepository.DeleteCategoryAsync(id))
        {
            await LoadCategories();
        }
        else
        {
            errorMessage = "Failed to delete category.";
        }
    }
}