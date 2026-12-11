namespace Taasinge.Migration.Cleaning;

/// <summary>
/// A value that could not be cleaned automatically and needs a person to look at it.
/// </summary>
/// <param name="SourceTable">Access table, e.g. "Sangbøger".</param>
/// <param name="SourceId">The row's Id in that table.</param>
/// <param name="Column">Access column, e.g. "Årstal".</param>
/// <param name="Value">The original value.</param>
/// <param name="Problem">What is wrong, in plain words.</param>
public record Issue(string SourceTable, string SourceId, string Column, string? Value, string Problem);
