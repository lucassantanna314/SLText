// PaintCache.Shared é estático e não thread-safe (a View só o usa na thread de UI):
// os testes que montam componentes não podem rodar em paralelo.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
