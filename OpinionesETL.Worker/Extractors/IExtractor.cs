namespace OpinionesETL.Worker.Extractors;

public interface IExtractor<T> //interface define qué debe hacer una clase, sin decir cómo.
{
    string Fuente { get; }
    Task<List<T>> ExtraerAsync();
}