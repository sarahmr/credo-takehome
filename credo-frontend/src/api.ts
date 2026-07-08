import type { Observation } from "./types/Observation";
import type { Patient } from "./types/Patient";

const localhost = "http://localhost:5020";

export const getAllPatients = async (): Promise<Patient[]> => {
  const response = await fetch(`${localhost}/patients`, {
    method: "GET",
  });

  return response.json() as Promise<Patient[]>;
};

export const getObservationsForPatient = async (patientId: string): Promise<Observation[]> => {
  const response = await fetch(`${localhost}/patients/${patientId}/observations`, {
    method: "GET",
  });

  return response.json() as Promise<Observation[]>;
};
