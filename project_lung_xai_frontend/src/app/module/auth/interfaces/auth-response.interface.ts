export interface authResponse {
    sucess: boolean;
    messdage: string;
    data: {
        token: string;
        user: UserResponse
    }
}

export interface UserResponse {
    cod_user: number;
    username: string;
    cod_role: number;
    name: string;
    password_hash: string;
    name_role: string;
}
