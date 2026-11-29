CREATE ROLE migrations LOGIN PASSWORD 'migrations';
CREATE ROLE application LOGIN PASSWORD 'application';
ALTER DATABASE kbagent OWNER TO migrations;
CREATE EXTENSION IF NOT EXISTS vector;
