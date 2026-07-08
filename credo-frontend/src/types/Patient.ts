import type { Observation } from "./Observation";

export type Patient = {
  id: string;
  firstName: string;
  lastName: string;
  gender: string;
  dateOfBirth: string;
  phoneNumber: string;
  address: string;
  email: string;
  observations: Observation[] | null;
};
