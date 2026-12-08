//Neo4j.Driver er den officielle .NET-driver til Neo4j. Det er gennem den, jeres C#-applikation
using Neo4j.Driver;

//GraphTransaction er jeres egen klasse til at håndtere kommunikationen med Neo4j
//og sikre, at alle Graph-repositories inden for samme Unit of Work arbejder med den samme databasetransaktion.

//Hvor Entity Framework allerede tilbyder denne funktionalitet gennem en DbContext,
//skal vi med Neo4j.Driver selv koordinere sessioner, transaktioner og queries.
namespace TravelApp.DataAccess.GraphRepositories.Transaction
{
    /// <summary>
    /// Manages a shared Neo4j session and transaction
    /// across graph repositories.
    /// </summary>
    public sealed class GraphTransaction : IAsyncDisposable
    {
        //En session er en logisk kommunikationskanal mellem applikationen og Neo4j. (bruges til at oprette transaktioner)
        private readonly IAsyncSession _session;

        //En transaktion samler en eller flere databaseoperationer, der skal behandles som én samlet enhed.
        private IAsyncTransaction? _transaction;

        private bool _committed;
        private bool _disposed;
        private bool _failed;

        //IDriver håndterer blandt andet forbindelser, autentificering og connection pooling. Den kan genbruges på tværs af hele applikationen.
        //IAsyncSession afgrænser kommunikationen med databasen. I vores implementation oprettes én session pr. Unit of Work.
        /// <summary>
        /// Initializes a Neo4j session for the specified database.
        /// </summary>
        public GraphTransaction(IDriver driver, string database)
        {
            _session = driver.AsyncSession(config => config.WithDatabase(database));
        }

        //Dette er den metode, som alle vores Graph-repositories anvender til at kommunikere med Neo4j.
        /// <summary>
        /// Executes a parameterized Cypher query within the shared transaction.
        /// </summary>
        public async Task<List<IRecord>> QueryAsync(string query, object? parameters = null)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_committed || _failed)
            {
                throw new InvalidOperationException("The transaction is no longer active.");
            }

            try
            {
                //vi kun opretter transaktionen, hvis den ikke allerede eksisterer.
                _transaction ??= await _session.BeginTransactionAsync();

                IResultCursor result = parameters is null
                    ? await _transaction.RunAsync(query)
                    : await _transaction.RunAsync(query, parameters);

                return await result.ToListAsync();
            }
            catch
            {
                _failed = true;
                throw;
            }
        }

        /// <summary>
        /// Commits all changes in the shared transaction.
        /// </summary>
        public async Task CommitAsync()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_failed)
            {
                throw new InvalidOperationException("A failed transaction cannot be committed.");
            }

            if (_committed)
            {
                return;
            }

            try
            {
                if (_transaction is not null)
                {
                    await _transaction.CommitAsync();
                }

                _committed = true;
            }
            catch
            {
                _failed = true;
                throw;
            }
        }

        /// <summary>
        /// Releases the transaction and session. Uncommitted changes are rolled back.
        /// </summary>
        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            try
            {
                if (_transaction is not null)
                {
                    await _transaction.DisposeAsync();
                }
            }
            finally
            {
                await _session.DisposeAsync();
            }
        }
    }
}