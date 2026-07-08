# Credo Take Home

## Overview

I used .NET 10 for the backend, React/TypeScript for the frontend, and SQLite as the database. Follow the instructions below to set up the development environment.

## Prerequisites:

Ensure you have the following installed on your system:

[.NET 10](https://dotnet.microsoft.com/en-us/download)
You'll also want to download the Entity Framework (.net orm) tools: `dotnet tool install -g dotnet-ef --version 10.0.9`

Node.js -- at least version 24 recommended

SQLite -- No additional set up needed. 

## Installation and running the program:

### Backend and Database Setup

Clone the repository and cd into the project directory (CredoBackend).

Restore dependencies:

`dotnet restore`

Create the db and apply database migrations:

`dotnet ef database update`

Run the background job to populate the database:
`curl -X POST http://localhost:5020/migration`

Run the backend server:

`dotnet run`

If you need to reset the db:

`dotnet ef database drop -f && dotnet ef database update`

To run tests:
`cd CredoBackend.Tests`
`dotnet test`

### Frontend Setup

Install dependencies:

`npm i`

Start the development server:

`npm run dev`

## Notes:
How I used AI: I used  AI for research, debugging, some code generation (models, tests), code review, and documentation creation (fhir-mapping).