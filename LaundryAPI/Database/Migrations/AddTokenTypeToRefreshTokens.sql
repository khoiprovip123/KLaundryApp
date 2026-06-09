-- Add TokenType column to RefreshTokens table
ALTER TABLE RefreshTokens
ADD TokenType NVARCHAR(10) NOT NULL DEFAULT 'app';

-- Update existing tokens to have correct type
-- Assuming existing tokens are for app users
UPDATE RefreshTokens
SET TokenType = 'app'
WHERE TokenType IS NULL OR TokenType = '';

-- Create index on TokenType for faster queries
CREATE INDEX IX_RefreshTokens_TokenType ON RefreshTokens(TokenType);
