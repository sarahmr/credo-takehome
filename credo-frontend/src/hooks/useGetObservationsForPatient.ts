import { useQuery } from "@tanstack/react-query";
import { getObservationsForPatient } from "../api";

export default function useGetObservationsForPatient(patientId: string | undefined) {
  return useQuery({
    queryKey: ["PATIENT_OBSERVATIONS", patientId],
    queryFn: () => getObservationsForPatient(patientId as string),
    enabled: !!patientId,
  });
}
