import { api } from "./Api";

export async function getWorkouts() {
    const response = await api.get("/api/workouts/bringAll");
    return response.data;
}

export async function createWorkoutSession(data) {
    const response = await api.post("/api/workout-sessions", data);
    return response.data;
}

export async function getWorkoutAdherence(startDate, endDate) {
    const response = await api.get("/api/workout-sessions/adherence", {
        params: {
            startDate,
            endDate
        }
    });

    return response.data;
}