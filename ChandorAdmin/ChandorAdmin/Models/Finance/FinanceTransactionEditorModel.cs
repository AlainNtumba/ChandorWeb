using System.ComponentModel.DataAnnotations;
using ChandorProject.Shared.Validation;

namespace ChandorAdmin.Models.Finance;

/// <summary>
/// Edit model for the finance transaction dialog; maps to
/// <see cref="ChandorProject.Shared.DTOs.Transaction.NewTransactionDto"/> on insert
/// and <see cref="ChandorProject.Shared.DTOs.Transaction.TransactionDto"/> on edit.
/// </summary>
public sealed class FinanceTransactionEditorModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Choisissez un type de transaction.")]
    public Guid? TransactionTypeId { get; set; }

    [Required(ErrorMessage = "La date est obligatoire.")]
    public DateTime? DateValue { get; set; }

    [Required(ErrorMessage = "L’heure est obligatoire.")]
    public DateTime? TimeValue { get; set; }

    [Required(ErrorMessage = "La catégorie est obligatoire.")]
    public Guid? CategoryId { get; set; }

    [Required(ErrorMessage = "Le montant est obligatoire.")]
    [DecimalRange(ErrorMessage = "Le montant doit être d’au moins 0,01.")]
    public decimal? Amount { get; set; }

    [Required(ErrorMessage = "La devise est obligatoire.")]
    public Guid? CurrencyId { get; set; }

    [StringLength(1000, ErrorMessage = "La note ne peut pas dépasser 1 000 caractères.")]
    public string TransactionNote { get; set; } = "";

    [Required(ErrorMessage = "Le compte est obligatoire.")]
    public Guid? AccountId { get; set; }

    public Guid DepartmentId { get; set; }
    public Guid DepartmentTeamId { get; set; }
}
