-- ============================================================
-- Nexus Terminal  –  sp_VarlikIslemi
-- Stored Procedure: Execute a BUY or SELL trade atomically.
--
-- Parameters:
--   @UserId        INT           – user performing the trade
--   @AssetSymbol   NVARCHAR(20)  – e.g. 'BTC', 'TSLA'
--   @Amount        DECIMAL(18,4) – USD value of the trade
--   @TradeType     NVARCHAR(10)  – 'BUY' or 'SELL'
--   @StatusMessage NVARCHAR(500) OUTPUT – result description
-- ============================================================

USE NexusTerminalDB;
GO

IF OBJECT_ID('dbo.sp_VarlikIslemi', 'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_VarlikIslemi;
GO

CREATE PROCEDURE dbo.sp_VarlikIslemi
    @UserId        INT,
    @AssetSymbol   NVARCHAR(20),
    @Amount        DECIMAL(18,4),
    @TradeType     NVARCHAR(10),
    @StatusMessage NVARCHAR(500) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    -- ── Working variables ──────────────────────────────────────────────
    DECLARE @CurrentPrice   DECIMAL(18,4);
    DECLARE @Quantity       DECIMAL(18,8);
    DECLARE @UserBalance    DECIMAL(18,4);
    DECLARE @HeldQty        DECIMAL(18,8);
    DECLARE @HeldAvgPrice   DECIMAL(18,4);
    DECLARE @NewAvgPrice    DECIMAL(18,4);
    DECLARE @NewQty         DECIMAL(18,8);

    -- ── 1. Fetch current asset price ───────────────────────────────────
    SELECT @CurrentPrice = CurrentPrice
    FROM   dbo.Assets
    WHERE  Symbol = @AssetSymbol;

    IF @CurrentPrice IS NULL
    BEGIN
        SET @StatusMessage = 'ERROR: Asset not found – ' + @AssetSymbol;
        RAISERROR(@StatusMessage, 16, 1);
        RETURN;
    END

    SET @Quantity = @Amount / @CurrentPrice;

    BEGIN TRANSACTION;

    BEGIN TRY
        -- ── 2. Lock the user row for update ───────────────────────────
        SELECT @UserBalance = Balance
        FROM   dbo.Users WITH (UPDLOCK, ROWLOCK)
        WHERE  UserId = @UserId;

        IF @UserBalance IS NULL
        BEGIN
            SET @StatusMessage = 'ERROR: User not found – ID ' + CAST(@UserId AS NVARCHAR);
            RAISERROR(@StatusMessage, 16, 1);
        END

        -- ── 3a. BUY logic ─────────────────────────────────────────────
        IF UPPER(@TradeType) = 'BUY'
        BEGIN
            IF @UserBalance < @Amount
            BEGIN
                SET @StatusMessage = 'ERROR: Insufficient balance. '
                    + 'Required: $' + CAST(@Amount AS NVARCHAR)
                    + '  Available: $' + CAST(@UserBalance AS NVARCHAR);
                RAISERROR(@StatusMessage, 16, 1);
            END

            -- Debit balance
            UPDATE dbo.Users
            SET    Balance = Balance - @Amount
            WHERE  UserId  = @UserId;

            -- Upsert Portfolio (recalculate weighted average price)
            IF EXISTS (SELECT 1 FROM dbo.Portfolio
                       WHERE UserId = @UserId AND AssetSymbol = @AssetSymbol)
            BEGIN
                SELECT @HeldQty      = Quantity,
                       @HeldAvgPrice = AvgBuyPrice
                FROM   dbo.Portfolio
                WHERE  UserId = @UserId AND AssetSymbol = @AssetSymbol;

                SET @NewQty      = @HeldQty + @Quantity;
                SET @NewAvgPrice = ((@HeldQty * @HeldAvgPrice) + @Amount) / @NewQty;

                UPDATE dbo.Portfolio
                SET    Quantity    = @NewQty,
                       AvgBuyPrice = @NewAvgPrice
                WHERE  UserId      = @UserId
                  AND  AssetSymbol = @AssetSymbol;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.Portfolio (UserId, AssetSymbol, Quantity, AvgBuyPrice)
                VALUES (@UserId, @AssetSymbol, @Quantity, @CurrentPrice);
            END
        END

        -- ── 3b. SELL logic ────────────────────────────────────────────
        ELSE IF UPPER(@TradeType) = 'SELL'
        BEGIN
            SELECT @HeldQty = ISNULL(Quantity, 0)
            FROM   dbo.Portfolio
            WHERE  UserId = @UserId AND AssetSymbol = @AssetSymbol;

            IF @HeldQty < @Quantity
            BEGIN
                SET @StatusMessage = 'ERROR: Insufficient holdings. '
                    + 'Trying to sell ' + CAST(@Quantity AS NVARCHAR)
                    + '  Held: '        + CAST(@HeldQty  AS NVARCHAR);
                RAISERROR(@StatusMessage, 16, 1);
            END

            -- Credit balance
            UPDATE dbo.Users
            SET    Balance = Balance + @Amount
            WHERE  UserId  = @UserId;

            -- Reduce or remove position
            SET @NewQty = @HeldQty - @Quantity;
            IF @NewQty < 0.00000001
                DELETE FROM dbo.Portfolio
                WHERE UserId = @UserId AND AssetSymbol = @AssetSymbol;
            ELSE
                UPDATE dbo.Portfolio
                SET    Quantity = @NewQty
                WHERE  UserId   = @UserId AND AssetSymbol = @AssetSymbol;
        END
        ELSE
        BEGIN
            SET @StatusMessage = 'ERROR: Invalid TradeType – must be BUY or SELL.';
            RAISERROR(@StatusMessage, 16, 1);
        END

        -- ── 4. Write audit record ──────────────────────────────────────
        INSERT INTO dbo.Transactions
            (UserId, AssetSymbol, TradeType, Quantity, PricePerUnit, TotalAmount, TradeDate)
        VALUES
            (@UserId, @AssetSymbol, UPPER(@TradeType),
             @Quantity, @CurrentPrice, @Amount, GETUTCDATE());

        COMMIT TRANSACTION;
        SET @StatusMessage = 'SUCCESS: ' + UPPER(@TradeType)
            + ' ' + CAST(@Quantity AS NVARCHAR) + ' ' + @AssetSymbol
            + ' @ $' + CAST(@CurrentPrice AS NVARCHAR);
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- Re-raise so ADO.NET catches it as SqlException
        DECLARE @ErrMsg  NVARCHAR(4000) = ERROR_MESSAGE();
        DECLARE @ErrSev  INT            = ERROR_SEVERITY();
        RAISERROR(@ErrMsg, @ErrSev, 1);
    END CATCH
END
GO
