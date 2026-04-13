namespace RestoAdmin.Application.Abstractions.Interfaces;

/// <summary>
/// Marca un request (comando/query) que contiene datos sensibles que no deben ser registrados en logs.
/// </summary>
public interface ISensitiveRequest { }