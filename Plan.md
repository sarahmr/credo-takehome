# Credo take home Part 1: Plan

## Overview
For migrating ~50k records I would create a background job that would run during hours of low traffic. This job would process the records in batches (maybe of 1000) and report errors per batch. API Limit errors would be retried with exponential drop off, but other errors would be reported to allow them to be investigated or retried. Additionally, there would be log lines reporting numbers of records migrated to further validate that all records were migrated successfully. 

In a production setting, I would either fetch all patients in bulk and all observations in bulk and then link the records, or find an API that allowed batch fetching of patients with observations. I wasn't able to find that in the documentation so for this prototype I decided to fetch a small set of patients and each of their observations individually to ensure there would be observations to view client-side. 

There's a resilience library for .NET applications called Polly that can be used to set up automatic retries, circuit breaker (systemic failure detection), and timeouts. I've used this library previously when working with an integration that had strict rate limits over one minute. In that case we referenced the rate-limit header to learn when Polly could retry the request and setting up something similar could work in this case to prevent failure due to hitting rate limits.

When considering idempotency, we don't want to try saving records that already exist as that will cause an exception to the unique constraint. But we may want to be able to run this again to add any missed records due to errors, so we can add a check to only save records that don't exist in the database. This doesn't address if the data has updated in the meantime, so a future iteration may look like an add or update method that's more comprehensive. In the prototype, I used Entity Framework for simplicity, but in a productionalized version, I would use the database's built-in upsert features.

## Data mapping
Please see the attached fhir-mapping.md for a breakdown of the data flow and how the FHIR properties are mapped to the schema in this repo. After fetching the data from the resource, I used mapper methods to transform the data into the shape needed for this project. For this take home project I chose only a few properties from each Patient and Observation, but in a real-world scenario I would work with a PM or other stakeholders to fully understand what data was needed and how it would be used. 

## Validation
Logging will be used to monitor both successful batch processing and failures. Record counts will validate to ensure that all records are accounted for, i.e. do the successes and failures add to the batch size? If not, the batch failed and will need to be retried and not saved to the database until successfully retrieved.

## Safety
To protect PHI, only ids will be used in errors and log lines.

## Rollback
Each batch of records will be handled independently. The job will fetch and map all the records and handle any errors prior to saving the successful records to the db. If an entire batch fails, the url will be logged so that it can be tried again. In a production setting, we could also persist the failed pages GUIDs for easier retrieval on retry. I would also want to spend more time making the job more resumable by storing additional details on the progress of the migration.
