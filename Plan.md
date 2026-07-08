# Credo take home Part 1: Plan

## Overview - how is your solution reliable, observable and takes into account API limits and other considerations?
For migrating ~50k records I would create a background job that would run during hours of low traffic. This job would process the records in batches (maybe of 1000) and report errors per batch. API Limit errors would be retried with exponential drop off, but other errors would be reported to allow them to be investigated or retried. Additionally, there would be log lines reporting numbers of records migrated to further validate that all records were migrated successfully. 

In this prototype, I fetched a number of patients and from those fetched the associated observation records. I parallelized the patient record fetches to improve the efficiency of this request. Even after parallelizing the observation requests, this prototype is still quite slow. The API has a low rate limit and, as a result, I had to shrink the concurrent requests down to 5. In a production setting, I might keep this parallelization but that would depend on the API limits (if they are as low in production I might consider another approach entirely) and server resources. I wouldn't want this migration to overload our resources. 

There's a resilience library for .NET applications called Polly that can be used to set up automatic retries, circuit breaker (systemic failure detection), and timeouts. I've used this library previously when working with an integration that had strict rate limits over one minute. In that case we referenced the rate-limit header to learn when Polly could retry the request and setting up something similar could work in this case to prevent failure due to hitting rate limits.

When considering idempotency, we don't want to try saving records that already exist as that will cause an exception to the unique constraint. But we may want to be able to run this again to add any missed records due to errors, so we can add a check to ownly save records that don't exist in the database. This doesn't address if the data has updated in the meantime, so a future iteration may look like an add or update method that's more comprehensive. In the prototype this check is run at the very end, after all the batches have been processed, but in a productionalized version, this should be refactored inside the while loop to be more efficient. 

## Data mapping - how you'd map FHIR Patient and Observation resources into a simpler internal model.
Please see the attached fhir-mapping.md for a breakdown of the data flow and how the FHIR properties are mapped to the schema in this repo. After fetching the data from the resource, I used mapper methods to transform the data into the shape needed for this project. For this take home project I chose only a few properties from each Patient and Observation, but in a real-world scenario I would work with a PM or other stakeholders to fully understand what data was needed and how it would be used. 

## Validation - how you'd confirm the migration actually succeeded and the data is correct.
Logging will be used to monitor both successful batch processing and failures. Record counts will validate to ensure that all records are accounted for, i.e. do the successes and failures add to the batch size? If not, the batch failed and will need to be retried and not saved to the database until successfully retrieved.

## Safety - how you'd handle PHI responsibly in a real version of this.
To protect PHI, only ids will be used in errors and log lines.

## Rollback
Each batch of records will be handled independently. The job will fetch and map all the records and handle any errors prior to saving the successful records to the db. If an entire batch fails, the url will be logged so that it can be tried again. 
