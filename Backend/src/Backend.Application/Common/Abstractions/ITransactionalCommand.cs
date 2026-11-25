namespace Backend.Application.Common.Abstractions;

/// <summary>Marks a command that saves more than once, or mixes saves with explicit SQL, so it runs in one transaction.</summary>
public interface ITransactionalCommand;
