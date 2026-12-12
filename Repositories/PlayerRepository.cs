using MySqlConnector;
using PVZH_Server.Data;
using PVZH_Server.Models;
using Dapper;
using PVZH_Server.DTOs;
using System.Text;
using Org.BouncyCastle.Asn1.IsisMtt.X509;

namespace PVZH_Server.Repositories;

public interface IPlayerRepository
{
    Task<Player?> GetPlayerByIdAsync(string playerId);
    Task<Player?> GetPlayerByNameAsync(string DisplayName);
    Task AddPlayer(string playerName, string password, string playerId,string ipAddress);
    Task SendFriendRequest(string senderId, string recipientId);
    Task<List<FriendRequestData>> GetFriendRequest(string playerId);
    Task DeleteFriendRequest(string senderId, string recipientId);
    Task EstablishRelationship(string player1Id,string player2Id);
    Task<List<RelationData>> GetRelationsAsync(string playerId);
    Task<List<(string PlayerId,string PlayerName,int Score)>> GetRank(int mode,int page);
    Task UpdateRank(string playerId, int newRank ,int mode);
    Task<int> GetRankPersonally(string playerId, int mode);
    Task<bool> AreFriends(string player1Id,string player2Id);
    Task<bool> HasSentFriendRequest(string requesterId,string friendId);
    Task StorageMessage(string fromId, string toId, string message);
    Task<List<MessageData>> GetMessages(string player1Id, string player2Id);
    Task<bool> IsCheaterByName(string playerId);
    Task<bool> IsCheaterByIP(string ipAddress);
    Task BanPlayer(string playerId, string playerName, int time);
    Task RemoveOutTimeCheaters();
    Task UnbanPlayer(string playerName);
    Task<List<Deck>> GetDeckByPlayer(string playerId);
    Task<Deck?> GetDeckById(long deckId);
    Task<Deck?> GetDeckByPlayerAndNameAndHero(string playerId, string name, int hero);
    Task<long> SaveDeck(string playerId,string name,string content,int hero);
    Task UpdateDeck(long deckId, string name, string content);
    Task DeleteDeck(long deckId);
    Task SaveProfile(string playerId,SaveStack saveStack);
}
public class PlayerRepository : IPlayerRepository
{
    private MySqlDb _db;
    public PlayerRepository(MySqlDb db)
    {
        _db = db;
    }
    public async Task<Player?> GetPlayerByIdAsync(string playerId)
    {
        await using var conn = _db.CreateMySqlConnection();
        return await conn.QueryFirstOrDefaultAsync<Player?>(
            """
            select
                *
            from players
            where PlayerID = @playerId
            """,
            new {playerId }
            );
    }
    public async Task<Player?> GetPlayerByNameAsync(string playerName)
    {
        await using var conn = _db.CreateMySqlConnection();
        return await conn.QueryFirstOrDefaultAsync<Player?>(
            """
            select
                *
            from players
            where DisplayName = @playerName
            """,
            new { playerName }
            );
    }
    public async Task AddPlayer(string playerName,string password,string playerId,string ipAddress)
    {
        await using var conn = _db.CreateMySqlConnection();
        await conn.OpenAsync();
        string sql = "insert into players (DisplayName,Password,PlayerID,IP) value (@playerName,@password,@playerId,@ipAddress)";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@playerName",playerName);
        cmd.Parameters.AddWithValue("@password", password);
        cmd.Parameters.AddWithValue("@playerId", playerId);
        cmd.Parameters.AddWithValue("@ipAddress",ipAddress);
        await cmd.ExecuteNonQueryAsync();
    }
    public async Task SendFriendRequest(string senderId,string recipientId)
    {
        await using var conn = _db.CreateMySqlConnection();
        await conn.ExecuteAsync(
            "insert into friendrequests (FRID,RequesterID,FriendID) value (@Id,@sender,@friend)",
            new {Id = Guid.NewGuid().ToString(),sender = senderId,friend = recipientId}
            );
    }
    public async Task<List<FriendRequestData>> GetFriendRequest(string playerId)
    {
        await using var conn = _db.CreateMySqlConnection();
        var rqs = await conn.QueryAsync<FriendRequestData>(
            """
            select
            frq.RequesterID as senderId,
            frq.FriendID as recipientId,
            rq.DisplayName as senderName,
            fr.DisplayName as recipientName
            from friendrequests frq
            inner join players rq on rq.PlayerID = frq.RequesterID
            inner join players fr on fr.PlayerID = frq.FriendID
            where fr.PlayerID = @playerId
            """
            ,
            new {playerId}
            );
        return [..rqs];
    }
    public async Task DeleteFriendRequest(string senderId,string recipientId)
    {
        await using var conn = _db.CreateMySqlConnection();
        await conn.ExecuteAsync(
            """
            delete
            from friendrequests
            where RequesterID = @senderId and FriendID = @recipientId
            """,
            new { senderId,recipientId}
            );
    }
    public async Task EstablishRelationship(string player1Id, string player2Id)
    {
        await using var conn = _db.CreateMySqlConnection();
        await conn.ExecuteAsync(
            "insert into relationship (ID,Player1,Player2) value (@Id,@player1,@player2)",
            new {Id = Guid.NewGuid().ToString(),player1 = player1Id,player2 = player2Id}
            );
    }
    public async Task<List<RelationData>> GetRelationsAsync(string playerId)
    {
        await using var conn = _db.CreateMySqlConnection();
        var rs = await conn.QueryAsync<RelationData>(
            """
            select
            r.Player1 as Player1Id,
            r.Player2 as Player2Id,
            p1.DisplayName as Player1Name,
            p2.DisplayName as Player2Name
            from relationship r
            inner join players p1 on p1.PlayerID = r.Player1
            inner join players p2 on p2.PlayerID = r.Player2
            where r.Player1 = @playerId
            union all
            select
            r.Player1 as Player1Id,
            r.Player2 as Player2Id,
            p1.DisplayName as Player1Name,
            p2.DisplayName as Player2Name
            from relationship r
            inner join players p1 on p1.PlayerID = r.Player1
            inner join players p2 on p2.PlayerID = r.Player2
            where r.Player2 = @playerId
            """,
            new {playerId}
            );
        return [.. rs];
    }
    public async Task<int> GetRankPersonally(string playerId,int mode = 1)
    {
        await using var conn = _db.CreateMySqlConnection();
        var rank = await conn.QueryFirstOrDefaultAsync<int?>(
            "select Score from `rank` where PlayerID = @playerId and Mode = @mode",
            new { playerId,mode }
        );
        return rank ?? 0;
    }
    public async Task UpdateRank(string playerId, int newRank, int mode = 1)
    {
        await using var conn = _db.CreateMySqlConnection();
        await conn.ExecuteAsync(
            "insert into `rank` (PlayerID,Score,Mode) value (@playerId,@newRank,@mode) on duplicate key update score = @newRank",
            new {playerId,newRank,mode }
            );
    }
    public async Task<List<(string PlayerId, string PlayerName, int Score)>> GetRank(int mode, int page)
    {
        int offset = (page - 1) * 50;
        await using var conn = _db.CreateMySqlConnection();
        var ranks = await conn.QueryAsync<(string PlayerId, string PlayerName, int Score)>(
            """
            select
            r.Score as Score,
            r.PlayerID as PlayerID,
            p.DisplayName as PlayerName
            from `rank` r
            inner join players p on r.PlayerID = p.PlayerID
            where Mode = @mode
            order by Score Desc
            limit 50 offset @offset
            """,
            new { mode, offset }
            );
        return [..ranks];
    }
    public async Task<bool> AreFriends(string player1Id, string player2Id)
    {
        await using var conn = _db.CreateMySqlConnection();
        return await conn.ExecuteScalarAsync<int>(
            """
            select
            count(1)
            from
            (
            select *
            from relationship
            where Player1 = @player1Id and Player2 = @player2Id
            union all
            select *
            from relationship
            where Player1 = @player2Id and Player2 = @player1Id
            ) as Temp
            """,
            new {player1Id,player2Id }
            ) > 0;
    }
    public async Task<bool> HasSentFriendRequest(string requesterId, string friendId)
    {
        await using var conn = _db.CreateMySqlConnection();
        return await conn.ExecuteScalarAsync<int>(
            """
            select
            count(1)
            from friendrequests
            where RequesterID = @requesterId and FriendID = @friendId
            """,
            new {requesterId,friendId}
            ) > 0;
    }
    public async Task StorageMessage(string fromId, string toId, string message)
    {
        await using var conn = _db.CreateMySqlConnection();
        await conn.OpenAsync();

        await using var transaction = await conn.BeginTransactionAsync();

        try
        {
            await conn.ExecuteAsync(
                "INSERT INTO messages (FromId, ToId, CreatedAt, Content) VALUES (@fromId, @toId, utc_timestamp(), @message)",
                new { fromId, toId, message },
                transaction);

            var NotToDelete = await conn.QueryAsync<long>(
                """
            SELECT Id FROM (
                SELECT Id, CreatedAt FROM messages 
                WHERE FromId = @fromId AND ToId = @toId
                UNION ALL
                SELECT Id, CreatedAt FROM messages 
                WHERE FromId = @toId AND ToId = @fromId
            ) AS CombinedMessages
            ORDER BY CreatedAt DESC
            LIMIT 50
            """,
                new { fromId, toId },
                transaction);

            if (NotToDelete.Count() >= 50)
            {
                await conn.ExecuteAsync(
                    """
                    delete from messages
                    where Id not in @ids
                      and ((FromId = @fromId and ToId = @toId)
                        or (FromId = @toId and ToId = @fromId)) 
                    """,
                    new { ids = NotToDelete,fromId,toId },
                    transaction);
            }

            await transaction.CommitAsync();
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            Console.WriteLine($"存储消息失败: {ex.Message}");
            throw;
        }
    }
    public async Task<List<MessageData>> GetMessages(string player1Id, string player2Id)
    {        
        await using var conn = _db.CreateMySqlConnection();
        var messageDatas = await conn.QueryAsync<MessageData>(
            """
            select
            `from`.DisplayName as FromName,
            `to`.DisplayName as ToName,
            ms.Content as Message,
            ms.CreatedAt
            from
            messages as ms
            inner join players `from` on `from`.PlayerID = ms.FromID
            inner join players `to` on `to`.PlayerID = ms.ToID
            where ms.FromID = @player1Id and ms.ToID = @player2Id
            union all
            select
            `from`.DisplayName as FromName,
            `to`.DisplayName as ToName,
            ms.Content as Message,
            ms.CreatedAt
            from
            messages as ms
            inner join players `from` on `from`.PlayerID = ms.FromID
            inner join players `to` on `to`.PlayerID = ms.ToID
            where ms.FromID = @player2Id and ms.ToID = @player1Id
            """,
            new {player1Id,player2Id }
            );
        return messageDatas.ToList();
    }
    public async Task<bool> IsCheaterByName(string playerName)
    {
        await using var conn = _db.CreateMySqlConnection();
        var now = DateTime.UtcNow;
        return await conn.ExecuteScalarAsync<bool>("""
            select
            exists  (
            select 1 
            from cheater
            where Name = @playerName
            and Until > @now
            )
            """,
            new {playerName,now });
    }
    public async Task<bool> IsCheaterByIP(string ipAddress)
    {
        await using var conn = _db.CreateMySqlConnection();
        var now = DateTime.UtcNow;
        return await conn.ExecuteScalarAsync<bool>("""
            select
            exists (
            select 1
            from cheater
            inner join players on cheater.ID = players.PlayerID
            where players.IP = @ipAddress
            and cheater.Until > @now
            )
            """,
            new { ipAddress,now });
    }
    public async Task BanPlayer(string playerId,string playerName ,int time)
    {
        await using var conn = _db.CreateMySqlConnection();
        var now = DateTime.UtcNow;
        var until = time == -1
            ? new DateTime(9999, 12, 31, 23, 59, 59, DateTimeKind.Utc)
            : now.AddSeconds(time);
        await conn.ExecuteAsync("""
            insert
            into cheater
            (ID,Name,BanAt,Until)
            value
            (@playerId,@playerName,@now,@until)
            """,
            new {playerId,playerName,now,until});
    }
    public async Task RemoveOutTimeCheaters()
    {
        await using var conn = _db.CreateMySqlConnection();
        var now = DateTime.UtcNow;
        await conn.ExecuteAsync(
            """
            delete
            from cheater
            where Until < @now
            """,
            new {now}
            );
    }
    public async Task UnbanPlayer(string playerName)
    {
        await using var conn = _db.CreateMySqlConnection();
        await conn.ExecuteAsync(
            """
            delete
            from cheater
            where Name = @playerName
            """,
            new {playerName}
            );
    }
    public async Task<List<Deck>> GetDeckByPlayer(string playerId)
    {
        await using var conn = _db.CreateMySqlConnection();
        var decks = await conn.QueryAsync<Deck>(
            """
            select
                Name,
                ID,
                Hero,
                Content
            from decks
            where PlayerID = @playerId
            """,
            new {playerId}
            );
        return decks.ToList();
    }
    public async Task<Deck?> GetDeckById(long deckId)
    {
        await using var conn = _db.CreateMySqlConnection();
        return await conn.QueryFirstOrDefaultAsync<Deck>(
            """
            select
                Name,
                ID,
                Content,
                Hero
            from decks
            where ID = @deckId
            """
            , new {deckId}
            );
    }
    public async Task<long> SaveDeck(string playerId,string name,string content,int hero)
    {
        await using var conn = _db.CreateMySqlConnection();
        return await conn.ExecuteScalarAsync<long>(
            """
            insert
            into decks
            (PlayerID,Name,Content,Hero)
            value
            (@playerId,@name,@content,@hero);
            select last_insert_id()
            """,
            new {playerId,name,content,hero}
            );
    }
    public async Task DeleteDeck(long deckId)
    {
        await using var conn = _db.CreateMySqlConnection();
        await conn.ExecuteAsync(
            """
            delete
            from decks
            where ID = @deckId
            """,
            new {deckId}
            );
    }
    public async Task SaveProfile(string playerId,SaveStack saveStack)
    {
        await using var conn = _db.CreateMySqlConnection();
        var param = new DynamicParameters();
        param.Add("@playerId",playerId);
        param.AddDynamicParams(saveStack);
        await conn.ExecuteAsync(
            """
            update players
            set
                Diamond = coalesce(
                @diamond,Diamond
                ),
                Spark = coalesce(
                @spark,Spark
                ),
                Ticket = coalesce(
                @ticket,Ticket
                )
            where PlayerID = @playerId
            """,
            param
            );
    }
    public async Task UpdateDeck(long deckId, string name, string content)
    {
        await using var conn = _db.CreateMySqlConnection();
        await conn.ExecuteAsync(
            """
            update decks
            set
                Name = @name,
                Content = @content
            where ID = @deckId
            """,
            new {deckId,name,content}
            );
    }
    public async Task<Deck?> GetDeckByPlayerAndNameAndHero(string playerId, string name, int hero)
    {
        await using var conn = _db.CreateMySqlConnection();
        return await conn.QueryFirstOrDefaultAsync<Deck>(
            """
            select
                Name,
                ID,
                Hero,
                Content
            from decks
            where PlayerID = @playerId
            and Name = @name
            and Hero = @hero
            """
            , new { playerId,name,hero}
            );
    }
}
