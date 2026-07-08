import { useQuery } from "@tanstack/react-query";
import { getAllPatients } from "../api";

export default function useGetAllPatients() {
  return useQuery({ queryKey: ["PATIENT_LIST"], queryFn: () => getAllPatients() });
}
