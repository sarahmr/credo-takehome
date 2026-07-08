import { useNavigate } from "react-router";
import useGetAllPatients from "./hooks/useGetAllPatients";
import { Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from "@mui/material";

export default function PatientList() {
  const { data: patientList } = useGetAllPatients();
  const navigate = useNavigate();

  const goToPatientObservations = (patientId: string) => {
    navigate(`patients/${patientId}/observations`);
  };

  return (
    <Stack>
      <Typography variant="h2">Patients</Typography>
      <TableContainer>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Last name</TableCell>
              <TableCell>First name</TableCell>
              <TableCell>Patient id</TableCell>
              <TableCell>Number of observations</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {patientList?.map((patient) => (
              <TableRow key={patient.id} onClick={() => goToPatientObservations(patient.id)}>
                <TableCell>{patient.lastName}</TableCell>
                <TableCell>{patient.firstName}</TableCell>
                <TableCell>{patient.id}</TableCell>
                <TableCell>{patient.observations?.length || "0"}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
    </Stack>
  );
}
