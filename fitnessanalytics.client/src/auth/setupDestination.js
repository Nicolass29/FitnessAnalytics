export function getSetupDestination(user) {
    if (!user.onboardingCompleted || !user.measurementsImported) return '/peso';
    if (!user.hasActiveDiet) return '/alimentacao';
    if (!user.workoutsImported) return '/treinos';
    return null;
}
